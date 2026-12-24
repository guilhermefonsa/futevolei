using System;
using System.Buffers.Binary;

namespace Ginga.Core
{
    /// <summary>
    /// Serialização binária determinística (little-endian) e checksum FNV-1a 64-bit
    /// para snapshots de Rollback Netcode e detecção de dessincronia em 120 Hz.
    /// Zero alocações no hot path.
    /// </summary>
    public static class StateSerializer
    {
        public const int FormatVersion = 1;
        public const int InputFrameSizeBytes = 9; // 2x float + 1x flags byte
        public const int MaxPlayers = 4;
        public const int MaxCraters = 4;

        // Header: Version (4) + Tick (4) + Hitstop (4) + Scores/Ginga (16) + Flags/Enums (3) + Pings (8) = 39 bytes
        private const int HeaderSizeBytes = 39;
        // Ball: 3x Vec3 (36) + Phase (1) + 2 bools (2) + 4 ints (16) + TeamSide (1) + 3 ints (12) = 68 bytes
        private const int BallSizeBytes = 68;
        // Player: Id (4) + 3 enums/bool (3) + 2x Vec2 (16) + 9 floats (36) + Blessing (1) = 60 bytes
        private const int PlayerSizeBytes = 60;
        // Crater: Vec2 (8) + 3 floats (12) = 20 bytes
        private const int CraterSizeBytes = 20;

        public const int SerializedSize =
            HeaderSizeBytes + BallSizeBytes + (MaxPlayers * PlayerSizeBytes) + (MaxCraters * CraterSizeBytes);

        public static int WriteState(WorldState state, Span<byte> destination)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            if (destination.Length < SerializedSize)
                throw new ArgumentException($"Buffer too small: expected at least {SerializedSize} bytes.", nameof(destination));

            int offset = 0;

            WriteInt(destination, ref offset, FormatVersion);
            WriteInt(destination, ref offset, state.Tick);
            WriteFloat(destination, ref offset, state.HitstopTimerS);
            WriteInt(destination, ref offset, state.ScoreLeft);
            WriteInt(destination, ref offset, state.ScoreRight);
            WriteInt(destination, ref offset, state.GingaLeft);
            WriteInt(destination, ref offset, state.GingaRight);
            WriteByte(destination, ref offset, state.SetFinished ? (byte)1 : (byte)0);
            WriteByte(destination, ref offset, (byte)state.SetWinner);
            WriteByte(destination, ref offset, (byte)state.ServingTeam);
            WriteFloat(destination, ref offset, state.PingSobeTimerS);
            WriteFloat(destination, ref offset, state.PingSoltaTimerS);

            // Ball
            WriteVec3(destination, ref offset, state.Ball.Position);
            WriteVec3(destination, ref offset, state.Ball.Velocity);
            WriteVec3(destination, ref offset, state.Ball.Spin);
            WriteByte(destination, ref offset, (byte)state.Ball.Phase);
            WriteByte(destination, ref offset, state.Ball.IsSuperSharkAttack ? (byte)1 : (byte)0);
            WriteByte(destination, ref offset, state.Ball.IsMagnetizedSet ? (byte)1 : (byte)0);
            WriteInt(destination, ref offset, state.Ball.TouchesOnCurrentSide);
            WriteInt(destination, ref offset, state.Ball.PerfectTouchesInChain);
            WriteInt(destination, ref offset, state.Ball.LastTouchPlayerId);
            WriteInt(destination, ref offset, state.Ball.LastTouchTick);
            WriteByte(destination, ref offset, (byte)state.Ball.LastTouchTeam);
            WriteInt(destination, ref offset, state.Ball.RallyCrossings);
            WriteInt(destination, ref offset, state.Ball.RemainingExtraBouncesLeft);
            WriteInt(destination, ref offset, state.Ball.RemainingExtraBouncesRight);

            // Players
            for (int i = 0; i < MaxPlayers; i++)
            {
                PlayerState p = state.Players[i];
                WriteInt(destination, ref offset, p.PlayerId);
                WriteByte(destination, ref offset, (byte)p.Team);
                WriteByte(destination, ref offset, (byte)p.Archetype);
                WriteByte(destination, ref offset, p.IsAI ? (byte)1 : (byte)0);
                WriteVec2(destination, ref offset, p.Position);
                WriteVec2(destination, ref offset, p.Velocity);
                WriteFloat(destination, ref offset, p.DiveTimerS);
                WriteFloat(destination, ref offset, p.DiveRecoveryTimerS);
                WriteFloat(destination, ref offset, p.DiveCooldownS);
                WriteFloat(destination, ref offset, p.SpecialCooldownS);
                WriteFloat(destination, ref offset, p.BufferedTouchTimerS);
                WriteFloat(destination, ref offset, p.BufferedAttackTimerS);
                WriteFloat(destination, ref offset, p.BufferedSuperTimerS);
                WriteFloat(destination, ref offset, p.BufferedSpecialTimerS);
                WriteFloat(destination, ref offset, p.CoyoteReachTimerS);
                WriteByte(destination, ref offset, (byte)p.EquippedBlessing);
            }

            // Craters
            for (int i = 0; i < MaxCraters; i++)
            {
                CraterState c = state.Craters[i];
                WriteVec2(destination, ref offset, c.Center);
                WriteFloat(destination, ref offset, c.Radius);
                WriteFloat(destination, ref offset, c.RemainingDurationS);
                WriteFloat(destination, ref offset, c.SlowMult);
            }

            return offset;
        }

        public static void ReadState(ReadOnlySpan<byte> source, WorldState target)
        {
            if (target == null)
                throw new ArgumentNullException(nameof(target));
            if (source.Length < SerializedSize)
                throw new ArgumentException($"Buffer too small: expected at least {SerializedSize} bytes.", nameof(source));

            int offset = 0;
            int version = ReadInt(source, ref offset);
            if (version != FormatVersion)
                throw new InvalidOperationException($"Unsupported WorldState format version: {version} (expected {FormatVersion}).");

            target.Tick = ReadInt(source, ref offset);
            target.HitstopTimerS = ReadFloat(source, ref offset);
            target.ScoreLeft = ReadInt(source, ref offset);
            target.ScoreRight = ReadInt(source, ref offset);
            target.GingaLeft = ReadInt(source, ref offset);
            target.GingaRight = ReadInt(source, ref offset);
            target.SetFinished = ReadByte(source, ref offset) != 0;
            target.SetWinner = (TeamSide)ReadByte(source, ref offset);
            target.ServingTeam = (TeamSide)ReadByte(source, ref offset);
            target.PingSobeTimerS = ReadFloat(source, ref offset);
            target.PingSoltaTimerS = ReadFloat(source, ref offset);

            BallState ball = default;
            ball.Position = ReadVec3(source, ref offset);
            ball.Velocity = ReadVec3(source, ref offset);
            ball.Spin = ReadVec3(source, ref offset);
            ball.Phase = (BallPhase)ReadByte(source, ref offset);
            ball.IsSuperSharkAttack = ReadByte(source, ref offset) != 0;
            ball.IsMagnetizedSet = ReadByte(source, ref offset) != 0;
            ball.TouchesOnCurrentSide = ReadInt(source, ref offset);
            ball.PerfectTouchesInChain = ReadInt(source, ref offset);
            ball.LastTouchPlayerId = ReadInt(source, ref offset);
            ball.LastTouchTick = ReadInt(source, ref offset);
            ball.LastTouchTeam = (TeamSide)ReadByte(source, ref offset);
            ball.RallyCrossings = ReadInt(source, ref offset);
            ball.RemainingExtraBouncesLeft = ReadInt(source, ref offset);
            ball.RemainingExtraBouncesRight = ReadInt(source, ref offset);
            target.Ball = ball;

            if (target.Players == null || target.Players.Length != MaxPlayers)
                target.Players = new PlayerState[MaxPlayers];

            for (int i = 0; i < MaxPlayers; i++)
            {
                PlayerState p = default;
                p.PlayerId = ReadInt(source, ref offset);
                p.Team = (TeamSide)ReadByte(source, ref offset);
                p.Archetype = (ArchetypeId)ReadByte(source, ref offset);
                p.IsAI = ReadByte(source, ref offset) != 0;
                p.Position = ReadVec2(source, ref offset);
                p.Velocity = ReadVec2(source, ref offset);
                p.DiveTimerS = ReadFloat(source, ref offset);
                p.DiveRecoveryTimerS = ReadFloat(source, ref offset);
                p.DiveCooldownS = ReadFloat(source, ref offset);
                p.SpecialCooldownS = ReadFloat(source, ref offset);
                p.BufferedTouchTimerS = ReadFloat(source, ref offset);
                p.BufferedAttackTimerS = ReadFloat(source, ref offset);
                p.BufferedSuperTimerS = ReadFloat(source, ref offset);
                p.BufferedSpecialTimerS = ReadFloat(source, ref offset);
                p.CoyoteReachTimerS = ReadFloat(source, ref offset);
                p.EquippedBlessing = (BlessingId)ReadByte(source, ref offset);
                target.Players[i] = p;
            }

            if (target.Craters == null || target.Craters.Length != MaxCraters)
                target.Craters = new CraterState[MaxCraters];

            for (int i = 0; i < MaxCraters; i++)
            {
                CraterState c = default;
                c.Center = ReadVec2(source, ref offset);
                c.Radius = ReadFloat(source, ref offset);
                c.RemainingDurationS = ReadFloat(source, ref offset);
                c.SlowMult = ReadFloat(source, ref offset);
                target.Craters[i] = c;
            }
        }

        public static ulong ComputeChecksum(WorldState state)
        {
            Span<byte> buffer = stackalloc byte[SerializedSize];
            int len = WriteState(state, buffer);
            return ComputeFnv1a64(buffer.Slice(0, len));
        }

        public static ulong ComputeFnv1a64(ReadOnlySpan<byte> data)
        {
            const ulong offsetBasis = 14695981039346656037UL;
            const ulong prime = 1099511628211UL;
            ulong hash = offsetBasis;
            for (int i = 0; i < data.Length; i++)
            {
                hash ^= data[i];
                hash *= prime;
            }
            return hash;
        }

        public static int WriteInput(in InputFrame input, Span<byte> destination)
        {
            if (destination.Length < InputFrameSizeBytes)
                throw new ArgumentException($"Buffer too small: expected at least {InputFrameSizeBytes} bytes.", nameof(destination));

            int offset = 0;
            WriteFloat(destination, ref offset, input.Move.X);
            WriteFloat(destination, ref offset, input.Move.Y);

            byte flags = 0;
            if (input.TouchPressed) flags |= 1 << 0;
            if (input.AttackPressed) flags |= 1 << 1;
            if (input.DivePressed) flags |= 1 << 2;
            if (input.SpecialPressed) flags |= 1 << 3;
            if (input.SuperPressed) flags |= 1 << 4;
            if (input.PingSobe) flags |= 1 << 5;
            if (input.PingSolta) flags |= 1 << 6;
            WriteByte(destination, ref offset, flags);

            return offset;
        }

        public static InputFrame ReadInput(ReadOnlySpan<byte> source)
        {
            if (source.Length < InputFrameSizeBytes)
                throw new ArgumentException($"Buffer too small: expected at least {InputFrameSizeBytes} bytes.", nameof(source));

            int offset = 0;
            float mx = ReadFloat(source, ref offset);
            float my = ReadFloat(source, ref offset);
            byte flags = ReadByte(source, ref offset);

            return new InputFrame
            {
                Move = new Vec2(mx, my),
                TouchPressed = (flags & (1 << 0)) != 0,
                AttackPressed = (flags & (1 << 1)) != 0,
                DivePressed = (flags & (1 << 2)) != 0,
                SpecialPressed = (flags & (1 << 3)) != 0,
                SuperPressed = (flags & (1 << 4)) != 0,
                PingSobe = (flags & (1 << 5)) != 0,
                PingSolta = (flags & (1 << 6)) != 0
            };
        }

        private static void WriteByte(Span<byte> buf, ref int offset, byte value)
        {
            buf[offset++] = value;
        }

        private static byte ReadByte(ReadOnlySpan<byte> buf, ref int offset)
        {
            return buf[offset++];
        }

        private static void WriteInt(Span<byte> buf, ref int offset, int value)
        {
            BinaryPrimitives.WriteInt32LittleEndian(buf.Slice(offset, 4), value);
            offset += 4;
        }

        private static int ReadInt(ReadOnlySpan<byte> buf, ref int offset)
        {
            int v = BinaryPrimitives.ReadInt32LittleEndian(buf.Slice(offset, 4));
            offset += 4;
            return v;
        }

        private static void WriteFloat(Span<byte> buf, ref int offset, float value)
        {
            // Canonicalize -0.0f to +0.0f so bit-exact checksums stay consistent.
            int bits = value == 0f ? 0 : BitConverter.SingleToInt32Bits(value);
            BinaryPrimitives.WriteInt32LittleEndian(buf.Slice(offset, 4), bits);
            offset += 4;
        }

        private static float ReadFloat(ReadOnlySpan<byte> buf, ref int offset)
        {
            int bits = BinaryPrimitives.ReadInt32LittleEndian(buf.Slice(offset, 4));
            offset += 4;
            return BitConverter.Int32BitsToSingle(bits);
        }

        private static void WriteVec2(Span<byte> buf, ref int offset, Vec2 v)
        {
            WriteFloat(buf, ref offset, v.X);
            WriteFloat(buf, ref offset, v.Y);
        }

        private static Vec2 ReadVec2(ReadOnlySpan<byte> buf, ref int offset)
        {
            return new Vec2(ReadFloat(buf, ref offset), ReadFloat(buf, ref offset));
        }

        private static void WriteVec3(Span<byte> buf, ref int offset, Vec3 v)
        {
            WriteFloat(buf, ref offset, v.X);
            WriteFloat(buf, ref offset, v.Y);
            WriteFloat(buf, ref offset, v.Z);
        }

        private static Vec3 ReadVec3(ReadOnlySpan<byte> buf, ref int offset)
        {
            return new Vec3(ReadFloat(buf, ref offset), ReadFloat(buf, ref offset), ReadFloat(buf, ref offset));
        }
    }
}
