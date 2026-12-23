// Steam lives behind this one file. Without the WW_STEAM define, and that means without the
// Facepunch.Steamworks library in the project, the class below still exists and simply says
// that it is not available. That is what keeps the rest of the game free of Steam types and
// what lets it start on a machine where no Steam client is running.
using System;
using System.Collections.Generic;
using WoodWorkshop.Core;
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
        public const string Missing = "net.nosteam";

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

            SteamNetworking.OnP2PSessionRequest += Asked;
            SteamMatchmaking.OnLobbyMemberJoined += Came;
            SteamMatchmaking.OnLobbyMemberLeave += Went;
            SteamMatchmaking.OnLobbyMemberDisconnected += Went;

            // Whatever is left from the game before this one is nobody's business any more.
            while (SteamNetworking.IsP2PPacketAvailable()) SteamNetworking.ReadP2PPacket();

            _started = true;
            return true;
        }

        /// <summary>
        /// Lets go of Steam's bells. One that is forgotten rings for a workshop that was shut
        /// an hour ago.
        /// </summary>
        void Unhook()
        {
            if (!_started) return;
            _started = false;

            SteamNetworking.OnP2PSessionRequest -= Asked;
            SteamMatchmaking.OnLobbyMemberJoined -= Came;
            SteamMatchmaking.OnLobbyMemberLeave -= Went;
            SteamMatchmaking.OnLobbyMemberDisconnected -= Went;
        }

        /// <summary>Only somebody who is in the lobby may talk to us.</summary>
        void Asked(SteamId who)
        {
            if (!Inside(who)) return;

            SteamFriendly.Keep(who);
            SteamNetworking.AcceptP2PSessionWithUser(who);
        }

        bool Inside(SteamId who)
        {
            if (!_lobby.HasValue) return false;
            if (!IsHost) return who == _host;

            foreach (var member in _lobby.Value.Members)
                if (member.Id == who) return true;

            return false;
        }

        void Came(Lobby lobby, Friend friend)
        {
            if (_lobby.HasValue && lobby.Id == _lobby.Value.Id) Joined(friend.Id);
        }

        void Went(Lobby lobby, Friend friend)
        {
            if (!_lobby.HasValue || lobby.Id != _lobby.Value.Id) return;

            // Steam hands the lobby to the next one when the host goes. The workshop was on
            // his computer, so for a guest that is the end of it.
            if (!IsHost && friend.Id == _host)
            {
                _events.Enqueue(new NetEvent
                {
                    Kind = NetEventKind.Disconnected,
                    Peer = 0,
                    Note = "net.closed"
                });
                return;
            }

            Left(friend.Id);
        }

        /// <summary>Goes up when we leave, so an answer that comes later knows it is too late.</summary>
        int _attempt;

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
                Fail(Missing);
                return;
            }

            IsHost = true;
            Become(LobbyState.Starting);

            int attempt = _attempt;
            var made = await SteamMatchmaking.CreateLobbyAsync(maxPlayers);

            if (attempt != _attempt)
            {
                if (made.HasValue) made.Value.Leave();
                return;
            }
            if (!made.HasValue)
            {
                Fail("net.steam.nolobby");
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
                Fail(Missing);
                return;
            }

            IsHost = false;
            Become(LobbyState.Connecting);
            JoinInfo = joinInfo;
            int attempt = _attempt;

            Lobby lobby;

            // An invitation names the lobby itself, so there is nothing to search for.
            if (!string.IsNullOrEmpty(joinInfo) &&
                joinInfo.StartsWith(LobbyPrefix, StringComparison.Ordinal))
            {
                ulong id;
                if (!ulong.TryParse(joinInfo.Substring(LobbyPrefix.Length), out id) || id == 0UL)
                {
                    Fail("net.steam.invite");
                    return;
                }

                lobby = new Lobby(id);
            }
            else
            {
                string code = LobbyCode.Clean(joinInfo);
                var found = await SteamMatchmaking.LobbyList.FilterDistanceWorldwide()
                                             .WithKeyValue(CodeKey, code).RequestAsync();
                if (attempt != _attempt) return;

                if (found == null || found.Length == 0)
                {
                    Fail(Lang.Pack("net.steam.nocode", joinInfo));
                    return;
                }

                lobby = found[0];
            }

            var entered = await lobby.Join();

            if (attempt != _attempt)
            {
                if (entered == RoomEnter.Success) lobby.Leave();
                return;
            }

            if (entered != RoomEnter.Success)
            {
                Fail(Lang.Pack("net.steam.refused", entered));
                return;
            }

            _lobby = lobby;
            _host = lobby.Owner.Id;
            _peers[0] = _host;
            SteamFriendly.Keep(_host);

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
            SteamFriendly.Keep(who);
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
            _attempt++;

            if (_lobby.HasValue) _lobby.Value.Leave();
            _lobby = null;

            // The goodbye is still on its way. Cutting the line now would cut it off.
            foreach (var id in _peers.Values) SteamFriendly.Hang(id);
            _peers.Clear();
            _numbers.Clear();
            _events.Clear();
            Unhook();

            IsHost = false;
            Become(LobbyState.Idle);
        }

        public void Send(int peer, byte[] data, bool surely = true)
        {
            SteamId target;
            if (!_peers.TryGetValue(IsHost ? peer : 0, out target)) return;
            SteamNetworking.SendP2PPacket(target, data, data.Length, 0,
                                          surely ? P2PSend.Reliable : P2PSend.Unreliable);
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
                if (packet.HasValue && Inside(packet.Value.SteamId))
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
        public void Dispose() => Leave();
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

        static long _askedAt = long.MinValue;

        /// <summary>
        /// Starts the client if it is not up. False means no Steam, and that is fine. Asked
        /// again every few seconds at most, the question alone costs a frame.
        /// </summary>
        public static bool Open()
        {
            if (_open) return true;

            long now = Clock.ElapsedMilliseconds;
            if (_askedAt != long.MinValue && now - _askedAt < 5000) return false;
            _askedAt = now;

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
            Cut();

            ulong waiting = _waiting;
            _waiting = 0UL;
            return waiting;
        }

        static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();

        /// <summary>Lines that are cut in a moment, and when.</summary>
        static readonly Dictionary<ulong, long> Hanging = new Dictionary<ulong, long>();

        /// <summary>Hangs up on somebody in two seconds, when the last words are through.</summary>
        internal static void Hang(SteamId who) => Hanging[who.Value] = Clock.ElapsedMilliseconds + 2000;

        /// <summary>They are back before the line was cut, so it stays.</summary>
        internal static void Keep(SteamId who) => Hanging.Remove(who.Value);

        static void Cut()
        {
            if (Hanging.Count == 0) return;

            ulong done = 0UL;
            foreach (var pair in Hanging) if (Clock.ElapsedMilliseconds >= pair.Value) done = pair.Key;
            if (done == 0UL) return;

            Hanging.Remove(done);
            SteamNetworking.CloseP2PSessionWithUser(done);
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
        public const string Missing = "net.nosteam.built";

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
        public void Send(int peer, byte[] data, bool surely = true) { }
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
