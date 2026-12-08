using System;

namespace WoodWorkshop.Net
{
    public enum TransportKind
    {
        /// <summary>Steam lobby with an eight character code. Needs a running Steam client.</summary>
        Steam,
        /// <summary>Address and port. Works on a LAN, in tests and without Steam.</summary>
        Direct
    }

    public enum LobbyState { Idle, Starting, Hosting, Connecting, Connected, Failed }

    /// <summary>
    /// The seam that keeps Steam out of the rest of the game. Only the Steam implementation of
    /// this interface is allowed to know Steam types, so the game still starts when no Steam
    /// client is running. The implementations land in M2.
    /// </summary>
    public interface ITransport : IDisposable
    {
        TransportKind Kind { get; }
        LobbyState State { get; }

        /// <summary>Lobby code for Steam, address and port for a direct join.</summary>
        string JoinInfo { get; }

        bool IsAvailable { get; }

        void Host(int maxPlayers);
        void Join(string joinInfo);
        void Leave();

        event Action<LobbyState> StateChanged;
    }
}
