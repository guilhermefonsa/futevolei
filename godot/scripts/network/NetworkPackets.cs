using System;
using System.Buffers.Binary;
using Ginga.Core;

namespace Ginga.Network
{
    public enum MessageType : byte
    {
        InputSync = 1,
        ChecksumSync = 2
    }

    public struct NetworkPacket
    {
        public MessageType Type;
        public bool HasChecksum;
        public byte PlayerSlot;
        public byte PeerId;
        public int Tick;
        public InputFrame Input;
        public ulong Checksum;
    }

    /// <summary>
    /// Codec binário little-endian compacto e determinístico.
    /// Header em 1 byte: MessageType (2b) | HasChecksum (1b) | PlayerSlot (2b) | PeerId (3b).
    /// Tamanhos: InputSync = 14 bytes (22 com checksum); ChecksumSync = 13 bytes.
    /// </summary>
    public static class NetworkPackets
    {
        public const int HeaderSizeBytes = 1;
        public const int TickSizeBytes = 4;
        public const int ChecksumSizeBytes = 8;

        public const int InputSyncSizeBytes = HeaderSizeBytes + TickSizeBytes + StateSerializer.InputFrameSizeBytes; // 14
        public const int InputSyncWithChecksumSizeBytes = InputSyncSizeBytes + ChecksumSizeBytes; // 22
        public const int ChecksumSyncSizeBytes = HeaderSizeBytes + TickSizeBytes + ChecksumSizeBytes; // 13

        public static bool TryEncodeInputSync(in NetworkPacket packet, Span<byte> destination, out int bytesWritten)
        {
            bool hasChecksum = packet.HasChecksum;
            int required = hasChecksum ? InputSyncWithChecksumSizeBytes : InputSyncSizeBytes;
            if (destination.Length < required || packet.PlayerSlot > 3 || packet.PeerId > 7)
            {
                bytesWritten = 0;
                return false;
            }

            destination[0] = PackHeader(MessageType.InputSync, hasChecksum, packet.PlayerSlot, packet.PeerId);
            BinaryPrimitives.WriteInt32LittleEndian(destination.Slice(1, 4), packet.Tick);
            StateSerializer.WriteInput(in packet.Input, destination.Slice(5, StateSerializer.InputFrameSizeBytes));

            if (hasChecksum)
                BinaryPrimitives.WriteUInt64LittleEndian(destination.Slice(14, 8), packet.Checksum);

            bytesWritten = required;
            return true;
        }

        public static bool TryEncodeChecksumSync(in NetworkPacket packet, Span<byte> destination, out int bytesWritten)
        {
            if (destination.Length < ChecksumSyncSizeBytes || packet.PlayerSlot > 3 || packet.PeerId > 7)
            {
                bytesWritten = 0;
                return false;
            }

            destination[0] = PackHeader(MessageType.ChecksumSync, true, packet.PlayerSlot, packet.PeerId);
            BinaryPrimitives.WriteInt32LittleEndian(destination.Slice(1, 4), packet.Tick);
            BinaryPrimitives.WriteUInt64LittleEndian(destination.Slice(5, 8), packet.Checksum);

            bytesWritten = ChecksumSyncSizeBytes;
            return true;
        }

        public static bool TryDecode(ReadOnlySpan<byte> source, out NetworkPacket packet)
        {
            packet = default;
            if (source.Length < HeaderSizeBytes + TickSizeBytes)
                return false;

            UnpackHeader(source[0], out MessageType type, out bool hasChecksum, out byte playerSlot, out byte peerId);
            int tick = BinaryPrimitives.ReadInt32LittleEndian(source.Slice(1, 4));

            if (type == MessageType.InputSync)
            {
                int required = hasChecksum ? InputSyncWithChecksumSizeBytes : InputSyncSizeBytes;
                if (source.Length < required)
                    return false;

                packet.Type = type;
                packet.HasChecksum = hasChecksum;
                packet.PlayerSlot = playerSlot;
                packet.PeerId = peerId;
                packet.Tick = tick;
                packet.Input = StateSerializer.ReadInput(source.Slice(5, StateSerializer.InputFrameSizeBytes));
                packet.Checksum = hasChecksum
                    ? BinaryPrimitives.ReadUInt64LittleEndian(source.Slice(14, 8))
                    : 0UL;
                return true;
            }

            if (type == MessageType.ChecksumSync)
            {
                if (source.Length < ChecksumSyncSizeBytes)
                    return false;

                packet.Type = type;
                packet.HasChecksum = true;
                packet.PlayerSlot = playerSlot;
                packet.PeerId = peerId;
                packet.Tick = tick;
                packet.Checksum = BinaryPrimitives.ReadUInt64LittleEndian(source.Slice(5, 8));
                return true;
            }

            return false;
        }

        private static byte PackHeader(MessageType type, bool hasChecksum, byte playerSlot, byte peerId)
        {
            int b = ((int)type & 0x03)
                  | (hasChecksum ? 0x04 : 0)
                  | ((playerSlot & 0x03) << 3)
                  | ((peerId & 0x07) << 5);
            return (byte)b;
        }

        private static void UnpackHeader(byte header, out MessageType type, out bool hasChecksum, out byte playerSlot, out byte peerId)
        {
            type = (MessageType)(header & 0x03);
            hasChecksum = (header & 0x04) != 0;
            playerSlot = (byte)((header >> 3) & 0x03);
            peerId = (byte)((header >> 5) & 0x07);
        }
    }
}
