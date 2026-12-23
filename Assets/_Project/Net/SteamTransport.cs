// Steam lives behind this one file. Without the WW_STEAM define, and that means without the
// Facepunch.Steamworks library in the project, the class below still exists and simply says
// that it is not available. That is what keeps the rest of the game free of Steam types and
// what lets it start on a machine where no Steam client is running.
using System;
using System.Collections.Generic;
#if WW_STEAM
using Steamworks;
using Steamworks.Data;
#endif

namespace WoodWorkshop.Net
{
    /// <summary>
    /// A friend with a workshop open, as plain data. The menu shows these, so they carry no
    /// Steam types: a name to read and a number to join.
    /// </summary>
    public struct OpenWorkshop
    {
        public string Who;
        public ulong Lobby;
    }

#if WW_STEAM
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

        /// <summary>
        /// What a join target looks like when it is a lobby and not a code. An invitation hands
        /// over a number, and the number goes through the same door as everything else.
        /// </summary>
        public const string LobbyPrefix = "steam:";

        /// <summary>The lobby this transport is in, for an invitation. Nought when there is none.</summary>
        public ulong Lobby => _lobby.HasValue ? _lobby.Value.Id.Value : 0UL;

        /// <summary>
        /// Why it did not work, in one line. With the library in place the only thing that can
        /// be missing is the client itself.
        /// </summary>
        public const string Missing = "Steam antwortet nicht, läuft der Client?";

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
            if (!SteamFriendly.Open()) return false;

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

            Lobby lobby;

            // An invitation names the lobby itself, so there is nothing to search for.
            if (!string.IsNullOrEmpty(joinInfo) &&
                joinInfo.StartsWith(LobbyPrefix, StringComparison.Ordinal))
            {
                ulong id;
                if (!ulong.TryParse(joinInfo.Substring(LobbyPrefix.Length), out id) || id == 0UL)
                {
                    Fail("Die Einladung nennt keine Werkstatt");
                    return;
                }

                lobby = new Lobby(id);
            }
            else
            {
                string code = LobbyCode.Clean(joinInfo);
                var found = await SteamMatchmaking.LobbyList.WithKeyValue(CodeKey, code).RequestAsync();

                if (found == null || found.Length == 0)
                {
                    Fail("Keine Werkstatt mit dem Code " + joinInfo);
                    return;
                }

                lobby = found[0];
            }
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

        /// <summary>
        /// Leaves the lobby and lets go of the wire. The Steam client itself stays up, because
        /// the menu keeps listening for invitations with it and shutting it down here would
        /// take that away. It goes down with the process.
        /// </summary>
        public void Dispose()
        {
            Leave();
            _started = false;
        }
    }

    /// <summary>
    /// Everything about Steam that is not a wire: who is listening for invitations, which
    /// friends have a workshop open, and the overlay that asks them in. The menu talks to this
    /// and never to Steam, which is the whole point of the one file.
    ///
    /// It owns the Steam client for the run of the game. A transport borrows it and gives it
    /// back without shutting it down, because an invitation can arrive long after a lobby was
    /// left.
    /// </summary>
    public static class SteamFriendly
    {
        static bool _open;
        static bool _listening;
        static ulong _waiting;
        static bool _readCommandLine;

        /// <summary>Starts the client if it is not up. False means no Steam, and that is fine.</summary>
        public static bool Open()
        {
            if (_open) return true;

            try
            {
                if (!SteamClient.IsValid) SteamClient.Init(SteamTransport.TestAppId, false);
                _open = SteamClient.IsValid;
            }
            catch
            {
                _open = false;
            }

            return _open;
        }

        public static bool Available
        {
            get
            {
                try { return Open(); }
                catch { return false; }
            }
        }

        /// <summary>
        /// Starts listening for invitations. Steam says "join this lobby" in two ways: the
        /// overlay while the game runs, and the command line when the game was started by the
        /// invitation itself. Both end up in the same number.
        /// </summary>
        public static void Listen()
        {
            if (!Open()) return;

            if (!_listening)
            {
                SteamFriends.OnGameLobbyJoinRequested += (lobby, who) => _waiting = lobby.Id.Value;
                _listening = true;
            }

            if (_readCommandLine) return;
            _readCommandLine = true;

            // Steam starts the game with +connect_lobby <id> when somebody accepted an
            // invitation while the game was closed.
            var args = Environment.GetCommandLineArgs();

            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] != "+connect_lobby") continue;

                ulong id;
                if (ulong.TryParse(args[i + 1], out id) && id != 0UL) _waiting = id;
                break;
            }
        }

        /// <summary>
        /// The lobby somebody asked us into, or nought. Taken out on reading, because an
        /// invitation is answered once.
        /// </summary>
        public static ulong Invitation()
        {
            if (_open) SteamClient.RunCallbacks();

            ulong waiting = _waiting;
            _waiting = 0UL;
            return waiting;
        }

        /// <summary>
        /// The friends who have a workshop open right now. Steam keeps this list in the client,
        /// so it is read and not asked for: whoever is playing this game and sits in a lobby is
        /// somebody we can walk into.
        /// </summary>
        public static int Workshops(List<OpenWorkshop> into)
        {
            if (into == null) return 0;
            into.Clear();

            if (!Open()) return 0;

            SteamClient.RunCallbacks();

            foreach (var friend in SteamFriends.GetFriends())
            {
                if (!friend.IsPlayingThisGame) continue;

                var game = friend.GameInfo;
                if (!game.HasValue) continue;

                var lobby = game.Value.Lobby;
                if (!lobby.HasValue || lobby.Value.Id.Value == 0UL) continue;

                into.Add(new OpenWorkshop { Who = friend.Name, Lobby = lobby.Value.Id.Value });
                if (into.Count >= 20) break;
            }

            return into.Count;
        }

        /// <summary>
        /// Opens Steam's own invitation window over the game. Valve's list of friends is the
        /// one the player knows, so there is no reason to build a worse one.
        /// </summary>
        public static bool Invite(ulong lobby)
        {
            if (lobby == 0UL || !Open()) return false;

            SteamFriends.OpenGameInviteOverlay(lobby);
            return true;
        }

        /// <summary>What a join target looks like for a lobby that was handed to us.</summary>
        public static string Target(ulong lobby) => SteamTransport.LobbyPrefix + lobby;
    }

#else
    /// <summary>
    /// Steam without the library. Says no, and says why, so the menu entry can grey itself out
    /// instead of the game falling over.
    /// </summary>
    public sealed class SteamTransport : ITransport
    {
        public const uint TestAppId = 480;

        /// <summary>What a join target looks like when it names a lobby.</summary>
        public const string LobbyPrefix = "steam:";

        /// <summary>No lobby without the library.</summary>
        public ulong Lobby => 0UL;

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

    /// <summary>
    /// The same door without the library behind it. Nobody is listening, nobody has a workshop
    /// open, and the invitation button stays grey.
    /// </summary>
    public static class SteamFriendly
    {
        public static bool Open() => false;
        public static bool Available => false;
        public static void Listen() { }
        public static ulong Invitation() => 0UL;

        public static int Workshops(List<OpenWorkshop> into)
        {
            if (into != null) into.Clear();
            return 0;
        }

        public static bool Invite(ulong lobby) => false;
        public static string Target(ulong lobby) => SteamTransport.LobbyPrefix + lobby;
    }

#endif
}
