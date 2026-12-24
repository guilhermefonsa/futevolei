using System;
using Ginga.Core;

namespace Ginga.Network
{
    /// <summary>
    /// Driver puro C# ligando MatchSimulation + RollbackBuffer + ITransport.
    /// Gerencia input delay, predição do peer remoto, detecção de misprediction e resimulação.
    /// </summary>
    public sealed class RollbackSession
    {
        private struct InputEntry
        {
            public int Tick;
            public bool Valid;
            public InputFrame Input;
        }

        public MatchSimulation Simulation { get; }
        public RollbackBuffer Buffer { get; }
        public ITransport Transport { get; }

        public int LocalPeerId { get; }
        public int LocalPlayerSlot { get; }
        public int RemotePeerId { get; }
        public int RemotePlayerSlot { get; }
        public int InputDelayFrames { get; }
        public int MaxRollbackFrames { get; }
        public int RedundantInputCount { get; }

        public int CurrentTick => Simulation.State.Tick;

        // Telemetry
        public int RollbackCount { get; private set; }
        public int MaxRollbackDepth { get; private set; }
        public int LastMismatchTick { get; private set; } = -1;
        public int PacketsSent { get; private set; }
        public int PacketsReceived { get; private set; }
        public int PacketsDropped { get; private set; }

        private readonly InputEntry[] _localHistory;
        private readonly InputEntry[] _remoteConfirmed;
        private readonly InputEntry[] _remoteApplied;
        private readonly int _historyCapacity;

        // Pre-allocated scratch buffers (zero heap allocation in steady state)
        private readonly InputFrame[] _tickInputs = new InputFrame[StateSerializer.MaxPlayers];
        private readonly InputFrame[] _scratchInputs = new InputFrame[StateSerializer.MaxPlayers];
        private readonly byte[] _sendBuffer = new byte[64];
        private readonly byte[] _recvBuffer = new byte[64];
        private InputFrame _lastKnownRemoteInput;

        public RollbackSession(
            MatchSimulation simulation,
            RollbackBuffer buffer,
            ITransport transport,
            int localPeerId,
            int localPlayerSlot,
            int remotePeerId,
            int remotePlayerSlot,
            int inputDelayFrames = 2,
            int maxRollbackFrames = 10,
            int redundantInputCount = 2)
        {
            Simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));
            Buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
            Transport = transport ?? throw new ArgumentNullException(nameof(transport));

            if (localPlayerSlot < 0 || localPlayerSlot >= StateSerializer.MaxPlayers)
                throw new ArgumentOutOfRangeException(nameof(localPlayerSlot));
            if (remotePlayerSlot < 0 || remotePlayerSlot >= StateSerializer.MaxPlayers)
                throw new ArgumentOutOfRangeException(nameof(remotePlayerSlot));

            LocalPeerId = localPeerId;
            LocalPlayerSlot = localPlayerSlot;
            RemotePeerId = remotePeerId;
            RemotePlayerSlot = remotePlayerSlot;
            InputDelayFrames = Math.Max(0, inputDelayFrames);
            MaxRollbackFrames = Math.Max(1, Math.Min(maxRollbackFrames, buffer.Capacity - 1));
            RedundantInputCount = Math.Max(1, redundantInputCount);

            _historyCapacity = Math.Max(64, buffer.Capacity * 4);
            _localHistory = new InputEntry[_historyCapacity];
            _remoteConfirmed = new InputEntry[_historyCapacity];
            _remoteApplied = new InputEntry[_historyCapacity];

            // Pre-fill initial delay ticks [0 .. InputDelayFrames - 1] with neutral input for both peers
            for (int t = 0; t < InputDelayFrames; t++)
            {
                SetEntry(_localHistory, t, default);
                SetEntry(_remoteConfirmed, t, default);
            }
        }

        /// <summary>
        /// Avança exatamente 1 tick determinístico:
        /// 1. Drena pacotes recebidos e detecta mispredictions passadas.
        /// 2. Se houver misprediction, executa rollback/resimulação até o tick atual.
        /// 3. Agenda input local em currentTick + InputDelayFrames e envia via ITransport.
        /// 4. Monta InputFrame[4], salva snapshot ANTES de Step, e executa Simulation.Step.
        /// </summary>
        public void Tick(InputFrame localInput)
        {
            int curTick = Simulation.State.Tick;

            int earliestMismatch = DrainIncomingPackets(curTick);
            if (earliestMismatch >= 0)
                PerformRollback(earliestMismatch, curTick);

            // Schedule local input with InputDelayFrames
            int targetLocalTick = curTick + InputDelayFrames;
            SetEntry(_localHistory, targetLocalTick, localInput);

            // Send local input (plus redundant previous ticks for resilience against loss/jitter)
            int startSend = Math.Max(0, targetLocalTick - RedundantInputCount + 1);
            for (int t = startSend; t <= targetLocalTick; t++)
            {
                if (!TryGetEntry(_localHistory, t, out InputFrame inp))
                    continue;

                var pkt = new NetworkPacket
                {
                    Type = MessageType.InputSync,
                    HasChecksum = false,
                    PlayerSlot = (byte)LocalPlayerSlot,
                    PeerId = (byte)LocalPeerId,
                    Tick = t,
                    Input = inp
                };
                if (NetworkPackets.TryEncodeInputSync(in pkt, _sendBuffer, out int written))
                {
                    if (Transport.Send(RemotePeerId, _sendBuffer.AsSpan(0, written), reliable: false))
                        PacketsSent++;
                }
            }

            // Assemble inputs for curTick
            Array.Clear(_tickInputs, 0, StateSerializer.MaxPlayers);
            if (TryGetEntry(_localHistory, curTick, out InputFrame loc))
                _tickInputs[LocalPlayerSlot] = loc;

            InputFrame rem;
            if (TryGetEntry(_remoteConfirmed, curTick, out InputFrame confirmedRem))
            {
                rem = confirmedRem;
                _lastKnownRemoteInput = confirmedRem;
            }
            else
            {
                rem = _lastKnownRemoteInput;
            }
            _tickInputs[RemotePlayerSlot] = rem;
            SetEntry(_remoteApplied, curTick, rem);

            // IMPORTANT: Save snapshot BEFORE calling Step (matches RollbackBuffer.Resimulate contract)
            Buffer.SaveState(Simulation.State, _tickInputs);
            Simulation.Step(_tickInputs);
        }

        /// <summary>
        /// Drena pacotes pendentes sem avançar o tick de simulação (útil para convergir no fim da partida/teste).
        /// </summary>
        public bool DrainAndRollbackIfNeeded()
        {
            int curTick = Simulation.State.Tick;
            int earliestMismatch = DrainIncomingPackets(curTick);
            if (earliestMismatch >= 0)
            {
                PerformRollback(earliestMismatch, curTick);
                return true;
            }
            return false;
        }

        private int DrainIncomingPackets(int curTick)
        {
            int earliestMismatch = -1;
            while (true)
            {
                int bytes = Transport.PollReceive(_recvBuffer, out int fromPeerId);
                if (bytes <= 0)
                    break;

                PacketsReceived++;
                if (!NetworkPackets.TryDecode(_recvBuffer.AsSpan(0, bytes), out NetworkPacket pkt))
                {
                    PacketsDropped++;
                    continue;
                }

                if (pkt.Type != MessageType.InputSync || pkt.PlayerSlot != RemotePlayerSlot)
                    continue;

                if (pkt.Tick < 0)
                {
                    PacketsDropped++;
                    continue;
                }

                // Ignore ticks evicted from active rollback window
                if (pkt.Tick < curTick)
                {
                    int oldestAllowed = Math.Max(Buffer.OldestTick, curTick - MaxRollbackFrames);
                    if (pkt.Tick < oldestAllowed || !Buffer.ContainsTick(pkt.Tick))
                    {
                        PacketsDropped++;
                        continue;
                    }
                }

                // Already confirmed? Skip duplicate
                if (TryGetEntry(_remoteConfirmed, pkt.Tick, out _))
                    continue;

                SetEntry(_remoteConfirmed, pkt.Tick, pkt.Input);

                if (pkt.Tick < curTick)
                {
                    if (TryGetEntry(_remoteApplied, pkt.Tick, out InputFrame applied) && !InputsEqual(applied, pkt.Input))
                    {
                        if (earliestMismatch < 0 || pkt.Tick < earliestMismatch)
                            earliestMismatch = pkt.Tick;
                    }
                }
            }

            return earliestMismatch;
        }

        private void PerformRollback(int earliestMismatch, int targetTick)
        {
            // Rebuild inputs in RollbackBuffer from earliestMismatch to targetTick - 1
            InputFrame carryRemote = _lastKnownRemoteInput;
            if (earliestMismatch > 0 && TryGetEntry(_remoteConfirmed, earliestMismatch - 1, out InputFrame prevConfirmed))
                carryRemote = prevConfirmed;
            else if (TryGetEntry(_remoteApplied, earliestMismatch, out InputFrame prevApplied))
                carryRemote = prevApplied;

            for (int t = earliestMismatch; t < targetTick; t++)
            {
                if (!Buffer.TryGetInputs(t, _scratchInputs))
                    return;

                if (TryGetEntry(_remoteConfirmed, t, out InputFrame confirmedRem))
                    carryRemote = confirmedRem;

                _scratchInputs[RemotePlayerSlot] = carryRemote;
                SetEntry(_remoteApplied, t, carryRemote);

                if (!Buffer.SaveInputs(t, _scratchInputs))
                    return;
            }

            _lastKnownRemoteInput = carryRemote;

            int depth = targetTick - earliestMismatch;
            if (Buffer.Resimulate(Simulation, earliestMismatch, targetTick, _scratchInputs))
            {
                RollbackCount++;
                LastMismatchTick = earliestMismatch;
                if (depth > MaxRollbackDepth)
                    MaxRollbackDepth = depth;
            }
        }

        private void SetEntry(InputEntry[] ring, int tick, InputFrame input)
        {
            int idx = GetSlot(tick);
            ring[idx] = new InputEntry
            {
                Tick = tick,
                Valid = true,
                Input = input
            };
        }

        private bool TryGetEntry(InputEntry[] ring, int tick, out InputFrame input)
        {
            if (tick < 0)
            {
                input = default;
                return false;
            }
            int idx = GetSlot(tick);
            if (ring[idx].Valid && ring[idx].Tick == tick)
            {
                input = ring[idx].Input;
                return true;
            }
            input = default;
            return false;
        }

        private int GetSlot(int tick)
        {
            int mod = tick % _historyCapacity;
            return mod < 0 ? mod + _historyCapacity : mod;
        }

        private static bool InputsEqual(in InputFrame a, in InputFrame b)
        {
            return a.Move.Equals(b.Move)
                && a.TouchPressed == b.TouchPressed
                && a.AttackPressed == b.AttackPressed
                && a.DivePressed == b.DivePressed
                && a.SpecialPressed == b.SpecialPressed
                && a.SuperPressed == b.SuperPressed
                && a.PingSobe == b.PingSobe
                && a.PingSolta == b.PingSolta;
        }
    }
}
