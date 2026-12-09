// Steam lives behind this one file. Without the WW_STEAM define, and that means without the
// Facepunch.Steamworks library in the project, the class below still exists and simply says
// that it is not available. That is what keeps the rest of the game free of Steam types and
// what lets it start on a machine where no Steam client is running.
using System;
using System.Collections.Generic;

namespace WoodWorkshop.Net
{
#if WW_STEAM
    using Steamworks;
    using Steamworks.Data;

    /// <summary>
    /// A Steam lobby with a code, friends' invitations and Steam's own relay. Only this file is
    /// allowed to know Steam types.
    ///
    /// Packets go over SteamNetworking, the old P2P interface. Valve calls it deprecated in
    /// favour of SteamNetworkingSockets, and the day that bites us, it bites inside this file
    /// and nowhere else.
    /// </summary>
    public sealed class SteamTransport : ITransport
    {
        /// <summary>Spacewar, Valve's test app. Our own id costs a hundred dollars and comes in M8.</summary>
        public const uint TestAppId = 480;
        const string CodeKey = "ww_code";

        readonly Queue<NetEvent> _events = new Queue<NetEvent>();
        readonly Dictionary<int, SteamId> _peers = new Dictionary<int, SteamId>();
        readonly Dictionary<ulong, int> _numbers = new Dictionary<ulong, int>();
        readonly Random _dice = new Random();

        Lobby? _lobby;
        SteamId _host;
        int _next = 1;
        bool _started;

        public TransportKind Kind => TransportKind.Steam;
        public LobbyState State { get; private set; } = LobbyState.Idle;
        public string JoinInfo { get; private set; }
        public bool IsHost { get; private set; }

        public event Action<LobbyState> StateChanged;

        public bool IsAvailable
        {
            get
            {
                try { return Boot(); }
                catch { return false; }
            }
        }

        bool Boot()
        {
            if (_started) return true;
            if (!SteamClient.IsValid) SteamClient.Init(TestAppId, false);
            if (!SteamClient.IsValid) return false;

            SteamNetworking.OnP2PSessionRequest += id => SteamNetworking.AcceptP2PSessionWithUser(id);
            SteamMatchmaking.OnLobbyMemberJoined += (lobby, friend) => Joined(friend.Id);
            SteamMatchmaking.OnLobbyMemberLeave += (lobby, friend) => Left(friend.Id);

            _started = true;
            return true;
        }

        void Become(LobbyState state)
        {
            if (State == state) return;
            State = state;
            var handler = StateChanged;
            if (handler != null) handler(state);
        }

        public async void Host(int maxPlayers)
        {
            if (!Boot())
            {
                Fail("Kein Steam, läuft es?");
                return;
            }

            IsHost = true;
            Become(LobbyState.Starting);

            var made = await SteamMatchmaking.CreateLobbyAsync(maxPlayers);
            if (!made.HasValue)
            {
                Fail("Steam gibt keine Lobby her");
                return;
            }

            _lobby = made.Value;
            _host = SteamClient.SteamId;

            string code = LobbyCode.Random(_dice);
            _lobby.Value.SetPublic();
            _lobby.Value.SetJoinable(true);
            _lobby.Value.SetData(CodeKey, LobbyCode.Clean(code));

            JoinInfo = code;
            Become(LobbyState.Hosting);
        }

        public async void Join(string joinInfo)
        {
            if (!Boot())
            {
                Fail("Kein Steam, läuft es?");
                return;
            }

            IsHost = false;
            Become(LobbyState.Connecting);
            JoinInfo = joinInfo;

            string code = LobbyCode.Clean(joinInfo);
            var found = await SteamMatchmaking.LobbyList.WithKeyValue(CodeKey, code).RequestAsync();

            if (found == null || found.Length == 0)
            {
                Fail("Keine Werkstatt mit dem Code " + joinInfo);
                return;
            }

            var lobby = found[0];
            var entered = await lobby.Join();
            if (entered != RoomEnter.Success)
            {
                Fail("Steam lässt uns nicht herein: " + entered);
                return;
            }

            _lobby = lobby;
            _host = lobby.Owner.Id;
            _peers[0] = _host;

            Become(LobbyState.Connected);
            _events.Enqueue(new NetEvent { Kind = NetEventKind.Connected, Peer = 0 });
        }

        void Joined(SteamId who)
        {
            if (!IsHost || who == SteamClient.SteamId) return;
            if (_numbers.ContainsKey(who.Value)) return;

            int number = _next++;
            _peers[number] = who;
            _numbers[who.Value] = number;
            _events.Enqueue(new NetEvent { Kind = NetEventKind.Connected, Peer = number });
        }

        void Left(SteamId who)
        {
            int number;
            if (!_numbers.TryGetValue(who.Value, out number)) return;

            _numbers.Remove(who.Value);
            _peers.Remove(number);
            SteamNetworking.CloseP2PSessionWithUser(who);
            _events.Enqueue(new NetEvent { Kind = NetEventKind.Disconnected, Peer = number });
        }

        public void Leave()
        {
            if (_lobby.HasValue) _lobby.Value.Leave();
            _lobby = null;

            foreach (var id in _peers.Values) SteamNetworking.CloseP2PSessionWithUser(id);
            _peers.Clear();
            _numbers.Clear();

            IsHost = false;
            Become(LobbyState.Idle);
        }

        public void Send(int peer, byte[] data)
        {
            SteamId target;
            if (!_peers.TryGetValue(IsHost ? peer : 0, out target)) return;
            SteamNetworking.SendP2PPacket(target, data, data.Length);
        }

        public void Broadcast(byte[] data)
        {
            if (!IsHost)
            {
                Send(0, data);
                return;
            }

            foreach (var pair in _peers)
                SteamNetworking.SendP2PPacket(pair.Value, data, data.Length);
        }

        public bool Poll(out NetEvent what)
        {
            if (_started) SteamClient.RunCallbacks();

            if (_events.Count > 0)
            {
                what = _events.Dequeue();
                return true;
            }

            if (_started && SteamNetworking.IsP2PPacketAvailable())
            {
                var packet = SteamNetworking.ReadP2PPacket();
                if (packet.HasValue)
                {
                    int from = 0;
                    if (IsHost && !_numbers.TryGetValue(packet.Value.SteamId.Value, out from))
                    {
                        // Somebody we have not filed yet. The lobby callback usually comes
                        // first, but a packet may overtake it.
                        Joined(packet.Value.SteamId);
                        _numbers.TryGetValue(packet.Value.SteamId.Value, out from);
                    }

                    what = new NetEvent
                    {
                        Kind = NetEventKind.Data,
                        Peer = from,
                        Data = packet.Value.Data
                    };
                    return true;
                }
            }

            what = default(NetEvent);
            return false;
        }

        void Fail(string note)
        {
            Become(LobbyState.Failed);
            _events.Enqueue(new NetEvent { Kind = NetEventKind.Failed, Note = note });
        }

        public void Dispose()
        {
            Leave();
            if (_started) SteamClient.Shutdown();
            _started = false;
        }
    }
#else
    /// <summary>
    /// Steam without the library. Says no, and says why, so the menu entry can grey itself out
    /// instead of the game falling over.
    /// </summary>
    public sealed class SteamTransport : ITransport
    {
        public const uint TestAppId = 480;

        /// <summary>What is missing, in one line, for whoever reads it in the console.</summary>
        public const string Missing =
            "Steam fehlt: Facepunch.Steamworks nach Assets/Plugins legen und WW_STEAM setzen";

        public TransportKind Kind => TransportKind.Steam;
        public LobbyState State { get; private set; } = LobbyState.Idle;
        public string JoinInfo => null;
        public bool IsAvailable => false;
        public bool IsHost => false;

        public event Action<LobbyState> StateChanged;

        readonly Queue<NetEvent> _events = new Queue<NetEvent>();

        void Fail()
        {
            State = LobbyState.Failed;
            var handler = StateChanged;
            if (handler != null) handler(State);
            _events.Enqueue(new NetEvent { Kind = NetEventKind.Failed, Note = Missing });
        }

        public void Host(int maxPlayers) => Fail();
        public void Join(string joinInfo) => Fail();
        public void Leave() { }
        public void Send(int peer, byte[] data) { }
        public void Broadcast(byte[] data) { }

        public bool Poll(out NetEvent what)
        {
            if (_events.Count > 0)
            {
                what = _events.Dequeue();
                return true;
            }

            what = default(NetEvent);
            return false;
        }

        public void Dispose() { }
    }
#endif
}
