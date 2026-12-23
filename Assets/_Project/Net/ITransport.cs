using System;

namespace WoodWorkshop.Net
{
    public enum TransportKind
    {
        /// <summary>Steam lobby with an eight character code. Needs a running Steam client.</summary>
        Steam,
        /// <summary>Address and port. Works on a LAN, in tests and without Steam.</summary>
        Direct,
        /// <summary>Host and guest in one process, for tests and for fake crew.</summary>
        Loopback
    }

    public enum LobbyState { Idle, Starting, Hosting, Connecting, Connected, Failed }

    public enum NetEventKind { Connected, Disconnected, Data, Failed }

    /// <summary>Something the transport noticed. Pulled, never pushed, so it lands on the main thread.</summary>
    public struct NetEvent
    {
        public NetEventKind Kind;
        /// <summary>Guest number on the host, zero for the host seen from a guest.</summary>
        public int Peer;
        public byte[] Data;
        public string Note;
    }

    /// <summary>
    /// The seam that keeps Steam out of the rest of the game. Only the Steam implementation of
    /// this interface is allowed to know Steam types, so the game still starts when no Steam
    /// client is running.
    ///
    /// A transport moves bytes and reports who came and went. It knows nothing about the
    /// workshop, and the sessions above it know nothing about sockets.
    /// </summary>
    public interface ITransport : IDisposable
    {
        TransportKind Kind { get; }
        LobbyState State { get; }

        /// <summary>Lobby code for Steam, address and port for a direct join.</summary>
        string JoinInfo { get; }

        bool IsAvailable { get; }
        bool IsHost { get; }

        void Host(int maxPlayers);
        void Join(string joinInfo);
        void Leave();

        /// <summary>
        /// To one guest from the host, or to the host from a guest. What does not have to arrive
        /// may get lost or come out of order, and holds nothing up when it does: a step from a
        /// moment ago is worth nothing once the next one is there.
        /// </summary>
        void Send(int peer, byte[] data, bool surely = true);

        /// <summary>To everybody. On a guest the same as sending to the host.</summary>
        void Broadcast(byte[] data);

        /// <summary>One event, or false when nothing is waiting. Call until it returns false.</summary>
        bool Poll(out NetEvent what);

        event Action<LobbyState> StateChanged;
    }
}
