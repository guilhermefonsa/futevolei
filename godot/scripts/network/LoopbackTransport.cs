using System;
using System.Collections.Generic;

namespace Ginga.Network
{
    public sealed class LoopbackProfile
    {
        public int BaseLatencyTicks { get; set; } = 3;
        public int MaxJitterTicks { get; set; } = 2;
        public float PacketLossProbability { get; set; } = 0f;
        public float DuplicateProbability { get; set; } = 0f;
        public bool AllowReorder { get; set; } = true;
        public int Seed { get; set; } = 1337;

        public LoopbackProfile Clone()
        {
            return new LoopbackProfile
            {
                BaseLatencyTicks = BaseLatencyTicks,
                MaxJitterTicks = MaxJitterTicks,
                PacketLossProbability = PacketLossProbability,
                DuplicateProbability = DuplicateProbability,
                AllowReorder = AllowReorder,
                Seed = Seed
            };
        }
    }

    /// <summary>
    /// Barramento virtual determinístico (sem DateTime / wall-clock).
    /// Simula latência base, jitter, perda, duplicação e reordenação com PRNG por Seed.
    /// </summary>
    public sealed class LoopbackBus
    {
        private struct ScheduledPacket
        {
            public int DeliverAtTick;
            public long SequenceId;
            public int FromPeerId;
            public int ToPeerId;
            public byte[] Payload;
        }

        private readonly Random _rng;
        private readonly Dictionary<int, LoopbackTransport> _peers = new Dictionary<int, LoopbackTransport>();
        private readonly List<ScheduledPacket> _inFlight = new List<ScheduledPacket>();
        private readonly Dictionary<long, int> _lastDeliverByPair = new Dictionary<long, int>();
        private long _nextSequenceId;

        public int CurrentTick { get; private set; }
        public int InFlightCount => _inFlight.Count;
        public int TotalPacketsSent { get; private set; }
        public int TotalPacketsDelivered { get; private set; }
        public int TotalPacketsDropped { get; private set; }
        public int TotalPacketsDuplicated { get; private set; }

        public LoopbackBus(int seed = 1337)
        {
            _rng = new Random(seed);
        }

        public LoopbackTransport CreatePeer(int peerId, LoopbackProfile profile = null)
        {
            var transport = new LoopbackTransport(this, peerId, profile ?? new LoopbackProfile());
            _peers[peerId] = transport;
            return transport;
        }

        public bool TryGetPeer(int peerId, out LoopbackTransport transport)
        {
            return _peers.TryGetValue(peerId, out transport);
        }

        internal bool Enqueue(int fromPeerId, int toPeerId, ReadOnlySpan<byte> payload, bool reliable, LoopbackProfile profile)
        {
            if (!_peers.ContainsKey(toPeerId))
                return false;

            TotalPacketsSent++;

            if (!reliable && profile.PacketLossProbability > 0f && _rng.NextDouble() < profile.PacketLossProbability)
            {
                TotalPacketsDropped++;
                return true;
            }

            byte[] copy = payload.ToArray();
            ScheduleSingle(fromPeerId, toPeerId, copy, profile);

            if (profile.DuplicateProbability > 0f && _rng.NextDouble() < profile.DuplicateProbability)
            {
                TotalPacketsDuplicated++;
                byte[] dupCopy = payload.ToArray();
                ScheduleSingle(fromPeerId, toPeerId, dupCopy, profile);
            }

            return true;
        }

        private void ScheduleSingle(int fromPeerId, int toPeerId, byte[] payload, LoopbackProfile profile)
        {
            int jitter = 0;
            if (profile.MaxJitterTicks > 0)
                jitter = _rng.Next(-profile.MaxJitterTicks, profile.MaxJitterTicks + 1);

            int delay = Math.Max(0, profile.BaseLatencyTicks + jitter);
            int deliverAt = CurrentTick + delay;

            long pairKey = ((long)fromPeerId << 32) | (uint)toPeerId;
            if (!profile.AllowReorder && _lastDeliverByPair.TryGetValue(pairKey, out int lastDeliver) && deliverAt < lastDeliver)
                deliverAt = lastDeliver;

            _lastDeliverByPair[pairKey] = deliverAt;

            _inFlight.Add(new ScheduledPacket
            {
                DeliverAtTick = deliverAt,
                SequenceId = _nextSequenceId++,
                FromPeerId = fromPeerId,
                ToPeerId = toPeerId,
                Payload = payload
            });
        }

        public void AdvanceTick()
        {
            CurrentTick++;
            DeliverDuePackets(deliverAll: false);
        }

        public void FlushAll()
        {
            DeliverDuePackets(deliverAll: true);
        }

        private void DeliverDuePackets(bool deliverAll)
        {
            if (_inFlight.Count == 0)
                return;

            var due = new List<ScheduledPacket>();
            for (int i = _inFlight.Count - 1; i >= 0; i--)
            {
                if (deliverAll || _inFlight[i].DeliverAtTick <= CurrentTick)
                {
                    due.Add(_inFlight[i]);
                    _inFlight.RemoveAt(i);
                }
            }

            if (due.Count == 0)
                return;

            due.Sort((a, b) =>
            {
                int cmp = a.DeliverAtTick.CompareTo(b.DeliverAtTick);
                return cmp != 0 ? cmp : a.SequenceId.CompareTo(b.SequenceId);
            });

            for (int i = 0; i < due.Count; i++)
            {
                var pkt = due[i];
                if (_peers.TryGetValue(pkt.ToPeerId, out var dest) && dest.State == ConnectionState.Connected)
                {
                    dest.EnqueueInbox(pkt.FromPeerId, pkt.Payload);
                    TotalPacketsDelivered++;
                }
            }
        }
    }

    public sealed class LoopbackTransport : ITransport
    {
        private struct InboxItem
        {
            public int FromPeerId;
            public byte[] Payload;
        }

        private readonly LoopbackBus _bus;
        private readonly Queue<InboxItem> _inbox = new Queue<InboxItem>();

        public int LocalPeerId { get; }
        public ConnectionState State { get; private set; }
        public LoopbackProfile Profile { get; }

        public int LastPacketDroppedCount { get; private set; }

        internal LoopbackTransport(LoopbackBus bus, int localPeerId, LoopbackProfile profile)
        {
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            LocalPeerId = localPeerId;
            Profile = profile ?? new LoopbackProfile();
            State = ConnectionState.Connected;
        }

        public bool Send(int targetPeerId, ReadOnlySpan<byte> payload, bool reliable = false)
        {
            if (State != ConnectionState.Connected)
                return false;
            int beforeDrops = _bus.TotalPacketsDropped;
            bool ok = _bus.Enqueue(LocalPeerId, targetPeerId, payload, reliable, Profile);
            if (_bus.TotalPacketsDropped > beforeDrops)
                LastPacketDroppedCount += (_bus.TotalPacketsDropped - beforeDrops);
            return ok;
        }

        public int PollReceive(Span<byte> receiveBuffer, out int fromPeerId)
        {
            if (State != ConnectionState.Connected || _inbox.Count == 0)
            {
                fromPeerId = -1;
                return 0;
            }

            InboxItem item = _inbox.Dequeue();
            fromPeerId = item.FromPeerId;
            int len = item.Payload.Length;
            if (len > receiveBuffer.Length)
                return 0;

            item.Payload.AsSpan().CopyTo(receiveBuffer);
            return len;
        }

        public void Disconnect(int peerId)
        {
            if (peerId == LocalPeerId)
                DisconnectAll();
        }

        public void DisconnectAll()
        {
            State = ConnectionState.Disconnected;
            _inbox.Clear();
        }

        internal void EnqueueInbox(int fromPeerId, byte[] payload)
        {
            _inbox.Enqueue(new InboxItem
            {
                FromPeerId = fromPeerId,
                Payload = payload
            });
        }
    }
}
