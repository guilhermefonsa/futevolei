using System;

namespace Ginga.Network
{
    public enum ConnectionState : byte
    {
        Disconnected = 0,
        Connecting = 1,
        Connected = 2,
        Closing = 3
    }

    /// <summary>
    /// Contrato puro de transporte de rede (C# sem dependência de Godot/GodotSteam).
    /// Permite testar Rollback Netcode offline via LoopbackTransport.
    /// </summary>
    public interface ITransport
    {
        int LocalPeerId { get; }
        ConnectionState State { get; }

        bool Send(int targetPeerId, ReadOnlySpan<byte> payload, bool reliable = false);
        int PollReceive(Span<byte> receiveBuffer, out int fromPeerId);
        void Disconnect(int peerId);
        void DisconnectAll();
    }
}
