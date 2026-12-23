using System.Collections.Generic;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Net;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The workshop on the wire. One component holds both ends: as a host it runs the lobby and
    /// does what guests ask for, as a guest it sends what this player wants and shows what comes
    /// back. The game itself stays the same single player game, which is why no station knows
    /// that any of this exists.
    /// </summary>
    public sealed class NetGame : MonoBehaviour, IHostWorld, IGuestWorld
    {
        public static NetGame Instance { get; private set; }

        public static bool IsHost => Instance != null && Instance._host != null && Instance._host.Running;
        public static bool IsGuest => Instance != null && Instance._guest != null && Instance._guest.Seated;

        /// <summary>
        /// Whether this computer is in somebody else's workshop. From the first picture until
        /// it is home again the company in memory is not its own.
        /// </summary>
        public static bool Away => Instance != null && Instance._visiting;

        public static bool Online => IsHost || IsGuest;

        /// <summary>How far the host lets a guest reach. The same as the local player's arm.</summary>
        public const float Reach = 3.4f;

        readonly Dictionary<int, RemoteAvatar> _avatars = new Dictionary<int, RemoteAvatar>();
        readonly Dictionary<int, IHoldInteractable> _holding = new Dictionary<int, IHoldInteractable>();

        /// <summary>On a guest: how far the bench has got that this player works at.</summary>
        readonly Dictionary<string, float> _progress = new Dictionary<string, float>();

        /// <summary>On a guest: the company in memory belongs to somebody else.</summary>
        bool _visiting;

        /// <summary>We have a seat, and the first picture of the workshop is on its way.</summary>
        bool _arriving;

        /// <summary>Why we were sent home. Dealt with once the wire is done talking.</summary>
        string _sentHome;

        /// <summary>
        /// The last thing the title says about a workshop somebody was in. Gone as soon as
        /// something new is started.
        /// </summary>
        public string Farewell { get; private set; }

        NetHost _host;
        NetClient _guest;
        ITransport _wire;
        LoopbackTransport _fakeHost;
        readonly List<NetClient> _fakes = new List<NetClient>();
        readonly List<FakeCrew> _fakeWorlds = new List<FakeCrew>();

        Transform _crowd;
        bool _dirty = true;
        string _name = "";

        public string Trouble { get; private set; }
        public string Where { get; private set; }

        /// <summary>The code to read out, for a direct join or for a Steam lobby.</summary>
        public string Code { get; private set; }

        /// <summary>What the host says this guest's work has got to. Shown instead of the local bar.</summary>
        public static float ProgressOf(string stationId)
        {
            float value;
            return Instance != null && Instance._progress.TryGetValue(stationId ?? "", out value) ? value : 0f;
        }

        void Awake()
        {
            Instance = this;
            _crowd = new GameObject("Mitspieler").transform;
            _crowd.SetParent(transform, false);

            // From here on Steam may hand us a lobby: somebody clicked join in their friends
            // list, or the game was started by an invitation. Without Steam this does nothing.
            SteamFriendly.Listen();
            Sounds.Heard = Hear;
        }

        void OnDestroy()
        {
            Shut();
            Sounds.Heard = null;
            if (Instance == this) Instance = null;
        }

        // ---------------------------------------------------------------- lobby

        public void StartHosting(string name)
        {
            Close();
            Take(name);

            var transport = new TcpTransport();
            _host = new NetHost();
            _host.Start(transport, this);
            _wire = transport;

            Where = transport.JoinInfo;
            Code = LobbyCode.ForAddress(TcpTransport.Address(), TcpTransport.Port);

            // A port that is taken is known at once.
            _host.Update(0.0);
            if (Refused()) return;

            Note(Lang.T("note.net.open", Where, Code));
        }

        /// <summary>
        /// A lobby over Steam. Needs a running Steam client and the library, and says so when
        /// either is missing instead of taking the game down with it.
        /// </summary>
        public void StartHostingOnSteam(string name)
        {
            var steam = Steam();
            if (steam == null) return;

            Close();
            Take(name);

            _host = new NetHost();
            _host.Start(steam, this);
            _wire = steam;
            _steam = steam;
            Where = "Steam";
            Note(Lang.T("note.net.steam"));
        }

        /// <summary>Everybody off their chairs, and the one at this computer onto the first.</summary>
        void Take(string name)
        {
            Trouble = null;
            Farewell = null;
            _name = string.IsNullOrEmpty(name) ? Lang.T("crew.host") : name;

            var company = Company;
            if (company == null) return;

            company.Crew.ClearAll();
            company.Crew.Me.Name = _name;
            company.Crew.Me.Seat = 0;
        }

        /// <summary>A Steam wire, or null with the reason in Trouble.</summary>
        SteamTransport Steam()
        {
            var steam = new SteamTransport();
            if (steam.IsAvailable) return steam;

            steam.Dispose();
            Fail(SteamTransport.Missing);
            return null;
        }

        void Fail(string packed)
        {
            Trouble = Lang.Unpack(packed);
            Note(Lang.T("note.net", Trouble));
        }

        /// <summary>Whether the doors could not be opened after all. Then they are shut again.</summary>
        bool Refused()
        {
            if (_host == null || _host.Trouble == null) return false;

            string why = _host.Trouble;
            Shut();
            Fail(why);
            return true;
        }

        SteamTransport _steam;

        /// <summary>
        /// The Steam lobby this game is in, or nought. The menu asks so it can show the invite
        /// button for a Steam lobby and hide it for a direct game.
        /// </summary>
        public ulong SteamLobby => _steam != null ? _steam.Lobby : 0UL;

        /// <summary>
        /// Address, address with port, a ten letter code for a direct join or an eight letter
        /// one for a Steam lobby. The length says which, so nobody has to pick a menu entry.
        /// </summary>
        public void JoinAt(string where, string name)
        {
            Close();
            Trouble = null;
            Farewell = null;
            _name = string.IsNullOrEmpty(name) ? Lang.T("crew.guest") : name;

            // An invitation names the lobby itself. It goes to Steam whatever it looks like,
            // because nobody types one of these by hand.
            bool invitation = !string.IsNullOrEmpty(where) &&
                              where.StartsWith(SteamTransport.LobbyPrefix,
                                               System.StringComparison.Ordinal);

            string clean = invitation ? where : LobbyCode.Clean(where);
            bool code = !invitation && LobbyCode.LooksLikeCode(where);

            if (invitation || (code && clean.Length == 8))
            {
                var steam = Steam();
                if (steam == null) return;

                _guest = new NetClient { Key = OwnKey() };
                _guest.Look = Settings.Look.Pack();
                _guest.Start(steam, this, _name, clean);
                _wire = steam;
                _steam = steam;
                Where = "Steam";
                Note(invitation
                     ? Lang.T("note.net.invited")
                     : Lang.T("note.net.looking", where));
                return;
            }

            string address = where;
            if (code)
            {
                int port;
                string found;
                if (!LobbyCode.ToAddress(clean, out found, out port))
                {
                    Fail("net.badcode");
                    return;
                }
                address = found + ":" + port;
            }

            var transport = new TcpTransport();
            _guest = new NetClient { Key = OwnKey() };
            _guest.Look = Settings.Look.Pack();
            _guest.Start(transport, this, _name, address);
            _wire = transport;
            Where = address;
            Note(Lang.T("note.net.knocking", address));
        }

        /// <summary>
        /// Hosts without a socket, for the fake crew and for tests. Same host, same messages,
        /// only the wire is shorter.
        /// </summary>
        public LoopbackTransport HostInHere(string name)
        {
            Close();
            Take(name);

            _fakeHost = new LoopbackTransport();
            _host = new NetHost();
            _host.Start(_fakeHost, this);
            _wire = _fakeHost;
            Where = "loopback";
            return _fakeHost;
        }

        /// <summary>Fake crew for one computer: real guests over a loopback wire.</summary>
        public void AddFakes(int count)
        {
            if (_host == null && _fakeHost == null) HostInHere(_name);

            if (_fakeHost == null)
            {
                // The real host runs on a socket, so the fakes get a wire of their own.
                HostInHere(_name);
            }

            for (int i = 0; i < count; i++)
            {
                var world = new FakeCrew(Company, "Dummy " + (_fakes.Count + 1));
                var client = new NetClient { Key = world.Name };
                client.Start(_fakeHost.JoinLocal(), world, world.Name, null);
                _fakes.Add(client);
                _fakeWorlds.Add(world);
            }

            Note("[Net] " + _fakes.Count + " dummies in the workshop");
        }

        public void SetLag(double seconds, double loss)
        {
            if (_fakeHost != null)
            {
                _fakeHost.Lag = seconds;
                _fakeHost.Loss = loss;
            }

            Note("[Net] delay " + (seconds * 1000.0) + " ms, loss " + (loss * 100.0) + " percent");
        }

        /// <summary>
        /// Hangs up, whichever end this is. Whoever was in somebody else's workshop stands in
        /// their own again afterwards, the way they left it.
        /// </summary>
        public void Close()
        {
            Shut();
            Home();
        }

        /// <summary>The wire, the bodies and everything that hung on them. Not the company.</summary>
        void Shut()
        {
            for (int i = 0; i < _fakes.Count; i++) _fakes[i].Stop();
            _fakes.Clear();
            _fakeWorlds.Clear();
            _fakeHost = null;

            // Nobody takes work with them that was still in a bench.
            var seats = new List<int>(_avatars.Keys);
            if (_host != null) for (int i = 0; i < seats.Count; i++) Release(seats[i]);

            if (_guest != null) _guest.Stop();
            if (_host != null) _host.Stop();
            _guest = null;
            _host = null;
            _wire = null;
            _steam = null;
            Code = null;

            _watched.Clear();
            _followed.Clear();
            _progress.Clear();
            _hauling.Clear();
            _haulingBelt.Clear();
            _picked.Clear();
            _swings.Clear();
            _heard.Clear();
            _picture.Again();

            foreach (var avatar in _avatars.Values) if (avatar != null) Destroy(avatar.gameObject);
            _avatars.Clear();
            _holding.Clear();

            var company = Company;
            if (company != null && !_visiting)
            {
                company.Crew.ClearAll();
                company.Crew.Me.Seat = 0;
            }
        }

        /// <summary>Back into the own workshop. Nothing happens when we never left it.</summary>
        void Home()
        {
            _arriving = false;
            _sentHome = null;
            if (!_visiting) return;

            _visiting = false;

            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            runtime.Return();
            Bootstrap.Rebuild();
        }

        public string Status()
        {
            if (IsHost) return Lang.T("net.status.host", Where, _host.CrewCount);

            if (_guest != null && _guest.Running)
                return Lang.T(_guest.Seated ? "net.status.guest" : "net.status.joining",
                              _guest.Seated ? _guest.CompanyName : Where);

            return Trouble ?? Lang.T("net.status.alone");
        }

        /// <summary>Knocking at a door that has not been opened yet.</summary>
        public static bool Knocking =>
            Instance != null && Instance._guest != null && !Instance._guest.Seated;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            Invited();

            if (_host != null)
            {
                RunHolds(dt);
                _host.Update(dt);
                if (Refused()) return;

                // A Steam lobby only hands out its code once Steam has made it.
                if (_steam != null && !string.IsNullOrEmpty(_steam.JoinInfo)) Code = _steam.JoinInfo;
            }

            for (int i = 0; i < _fakes.Count; i++)
            {
                _fakeWorlds[i].Wander(dt);
                _fakes[i].Update(dt);
            }

            if (_guest != null)
            {
                _guest.Update(dt);
                if (_guest != null && !_guest.Running) SentHome();
            }
        }

        /// <summary>
        /// The other side is gone or never opened. Whoever was in there stands in front of the
        /// title again, with the reason under it, and their own workshop behind it.
        /// </summary>
        void SentHome()
        {
            string why = _sentHome ?? _guest.Trouble ?? "net.lost";
            bool inside = _visiting;

            Shut();
            Fail(why);
            string said = Trouble;
            Home();

            if (!inside) return;

            Farewell = said;
            var open = GameFlow.OpenPage;
            if (open != null) open("titel");
        }

        /// <summary>
        /// An invitation that came in over Steam. Whoever accepted one wants to be in that
        /// workshop, so this walks in without asking again. A host stays a host: the one who
        /// has people in his hall does not leave it because somebody else waved.
        /// </summary>
        void Invited()
        {
            ulong lobby = SteamFriendly.Invitation();
            if (lobby == 0UL) return;

            if (Online && IsHost)
            {
                Note(Lang.T("note.net.invited.busy"));
                return;
            }

            JoinAt(SteamFriendly.Target(lobby), Settings.PlayerName);
        }

        // ---------------------------------------------------------------- what a guest wants

        /// <summary>Sends a wish to the host. On a host this does it at once.</summary>
        public static void Ask(IntentKind kind, string target = null, int a = 0, int b = 0)
        {
            if (Instance == null) return;
            if (Instance._guest != null && Instance._guest.Seated)
                Instance._guest.Want(kind, target, a, b);
        }

        /// <summary>
        /// Another slot in the hand. Counted, because the picture that comes back a moment
        /// later may still be one from before it.
        /// </summary>
        public static void Pick(int slot)
        {
            if (!IsGuest) return;
            Instance._picks++;
            Ask(IntentKind.Select, null, slot, Instance._picks);
        }

        int _picks;

        /// <summary>On the host: the last pick heard from every seat.</summary>
        readonly Dictionary<int, int> _picked = new Dictionary<int, int>();

        /// <summary>Whether somebody else is pushing this machine or this section around.</summary>
        public static bool Pushed(object thing)
        {
            if (Instance == null || thing == null) return false;

            foreach (var pair in Instance._hauling) if (ReferenceEquals(pair.Value, thing)) return true;
            foreach (var pair in Instance._haulingBelt) if (ReferenceEquals(pair.Value, thing)) return true;
            return false;
        }

        void RunHolds(float dt)
        {
            if (_holding.Count == 0) return;

            var done = new List<int>();
            foreach (var pair in _holding)
            {
                var avatar = Avatar(pair.Key);
                var work = pair.Value;
                if (avatar == null || work == null || (work as MonoBehaviour) == null)
                {
                    done.Add(pair.Key);
                    continue;
                }

                work.Hold(avatar.Actor, dt);
            }

            for (int i = 0; i < done.Count; i++) _holding.Remove(done[i]);
        }

        // ---------------------------------------------------------------- host side

        CompanyState Company
        {
            get
            {
                var runtime = GameRuntime.Instance;
                return runtime != null ? runtime.Company : null;
            }
        }

        public string ContentHash
        {
            get
            {
                var runtime = GameRuntime.Instance;
                return runtime != null && runtime.Content != null ? runtime.Content.Fingerprint : "";
            }
        }

        public string CompanyName => Company != null ? Company.CompanyName : "";

        public void Accept(int player, string key, string name, string look)
        {
            var company = Company;
            if (company == null) return;

            // Filed under the number their computer made up, so a new name keeps the old pack.
            // Two copies of the game on one computer share that number, the second gets a mark.
            string id = "key:" + (string.IsNullOrEmpty(key) ? name : key);
            string free = id;
            for (int n = 2; Taken(company, free, player); n++) free = id + "#" + n;

            // Before there were numbers people were filed under their name. The pack from back
            // then still belongs to them.
            var old = company.Crew.Find("direkt:" + name);
            if (old != null && !old.Here && company.Crew.Find(free) == null) old.Key = free;

            var member = company.Crew.Seat(player, free, name);
            member.Appearance = look ?? "";
            Avatar(player, member);
            _dirty = true;

            Announce(member, Lang.Pack("did.joined", name));
            Note("[Net] " + name + " +");
        }

        /// <summary>The number this computer goes by in other people's workshops. Made up once.</summary>
        static string OwnKey()
        {
            const string where = "ww.key";
            string key = PlayerPrefs.GetString(where, "");
            if (!string.IsNullOrEmpty(key)) return key;

            key = System.Guid.NewGuid().ToString("N");
            if (GameRuntime.UnderTest) return key;

            PlayerPrefs.SetString(where, key);
            PlayerPrefs.Save();
            return key;
        }

        /// <summary>Whether somebody who is in the workshop right now already goes by this key.</summary>
        bool Taken(CompanyState company, string key, int player)
        {
            foreach (var seat in _avatars.Keys)
            {
                var who = seat != player ? company.Crew.At(seat) : null;
                if (who != null && who.Key == key) return true;
            }
            return false;
        }

        public void Forget(int player)
        {
            var company = Company;
            Release(player);

            // Their signs go with them. A sign is a word to the others, and somebody who left
            // the workshop has nothing more to say in it.
            if (company != null)
            {
                var who = company.Crew.At(player);
                if (who != null)
                {
                    company.Marks.Forget(who.Key);
                    Announce(who, Lang.Pack("did.left", who.Name));
                }

                company.Crew.Clear(player);
            }

            var avatar = Avatar(player);
            if (avatar != null)
            {
                Note("[Net] " + avatar.Name + " -");
                Destroy(avatar.gameObject);
            }

            _avatars.Remove(player);
            _holding.Remove(player);
            _dirty = true;
        }

        /// <summary>
        /// Whatever somebody had their hands on is free again: the saw stops, the piece comes
        /// out of the lathe and into their pack, and what they pushed stays where it was.
        /// </summary>
        void Release(int player)
        {
            EndHold(player);

            foreach (var bench in Lathe.All)
                if (bench.Job != null && bench.Seat == player) bench.Give();

            _hauling.Remove(player);
            _haulingBelt.Remove(player);
            _picked.Remove(player);
            _swings.Remove(player);
        }

        public void Place(int player, PlayerFrame frame)
        {
            var avatar = Avatar(player);
            if (avatar != null) avatar.Aim(frame);
        }

        public void Apply(int player, NetIntent intent)
        {
            var avatar = Avatar(player);
            if (avatar == null) return;
            var actor = avatar.Actor;

            switch (intent.Kind)
            {
                case IntentKind.Use:
                {
                    // Counted whether it lands or not. The guest waits for the count and not for
                    // the hit, see FellableTree.
                    if (intent.B == FellableTree.SwingMark)
                    {
                        int before;
                        _swings.TryGetValue(player, out before);
                        _swings[player] = before + 1;
                    }

                    // The board is not a thing you press, it is a window with buttons, so its
                    // two answers come over the same key with a mark in front.
                    if (intent.Target != null && intent.Target.StartsWith(Noticeboard.TakeMark))
                    {
                        Company.Orders.Take(intent.Target.Substring(Noticeboard.TakeMark.Length),
                                            Company.Clock);
                        _dirty = true;
                        break;
                    }

                    if (intent.Target != null && intent.Target.StartsWith(Noticeboard.HandMark))
                    {
                        Deliver(player, intent.Target.Substring(Noticeboard.HandMark.Length));
                        _dirty = true;
                        break;
                    }

                    // Somebody out in the wood loading up at a landing. It goes into their
                    // pack, not into the host's.
                    if (intent.Target != null && intent.Target.StartsWith(ForestLanding.LoadMark))
                    {
                        Fetch(player, avatar, intent.Target.Substring(ForestLanding.LoadMark.Length));
                        _dirty = true;
                        break;
                    }

                    // What has a name is meant by it. Looking for something else when the name
                    // is gone would pick up a different log than the one that was aimed at.
                    var thing = string.IsNullOrEmpty(intent.Target) ? LookingAt(avatar)
                                                                    : NetThings.Find(intent.Target);
                    if (thing == null || !Near(avatar, thing)) break;

                    var tree = thing as FellableTree;
                    if (tree != null)
                    {
                        _quiet = player;
                        if (tree.CanInteract(actor)) tree.Swing(actor, intent.A);
                        _quiet = -1;
                        break;
                    }

                    // A bench with nothing to work on still gives out what lies in its tray.
                    if (thing.CanInteract(actor) || thing is IHoldInteractable) thing.Interact(actor);
                    _dirty = true;
                    break;
                }

                case IntentKind.Mark:
                {
                    // Where the guest says it stands, but the height comes from the body the
                    // host has for it. A guest cannot sign the ceiling.
                    var who = Company.Crew.At(player) ?? Company.Crew.Me;
                    float height = avatar != null ? avatar.transform.position.y : 0f;

                    Signs.Leave(GameRuntime.Instance, who,
                                new Vector3(intent.A / 100f, height, intent.B / 100f));
                    _dirty = true;
                    break;
                }

                case IntentKind.Wrench:
                {
                    var section = NetThings.Find(intent.Target) as BeltThing;
                    if (section != null && Near(avatar, section)) section.Wrench(actor);
                    _dirty = true;
                    break;
                }

                case IntentKind.HoldBegin:
                {
                    var work = (string.IsNullOrEmpty(intent.Target)
                                ? LookingAt(avatar) : NetThings.Find(intent.Target)) as IHoldInteractable;

                    EndHold(player);
                    if (work == null || !Near(avatar, work) || !work.CanInteract(actor)) break;

                    work.BeginHold(actor);
                    _holding[player] = work;

                    var place = work as HandStation;
                    if (place != null) place.Round = intent.A;
                    break;
                }

                case IntentKind.HoldEnd:
                {
                    // Letting go at the lathe means taking the piece off unfinished.
                    var lathe = NetThings.Find(intent.Target) as Lathe;
                    if (lathe != null && lathe.Seat == player) lathe.Give();
                    EndHold(player);
                    break;
                }

                case IntentKind.Select:
                    actor.Carry.Select(intent.A);
                    _picked[player] = intent.B;
                    _dirty = true;
                    break;

                case IntentKind.Drop:
                    actor.Carry.Drop();
                    _dirty = true;
                    break;

                case IntentKind.Stroke:
                {
                    var station = NetThings.Find(intent.Target) as HandStation;
                    if (station == null || station.Seat != player) break;

                    _quiet = player;
                    station.Hear(intent.A, intent.B);
                    _quiet = -1;
                    break;
                }

                case IntentKind.Guide:
                {
                    var lathe = NetThings.Find(intent.Target) as Lathe;
                    if (lathe != null && lathe.Seat == player) lathe.Guide(intent.A, intent.B);
                    break;
                }

                case IntentKind.Wheel:
                {
                    var lathe = NetThings.Find(intent.Target) as Lathe;
                    if (lathe != null && lathe.Seat == player) lathe.Turn(intent.A);
                    break;
                }

                case IntentKind.Shift:
                {
                    Shift(player, avatar, intent.Target, intent.A, intent.B);
                    _dirty = true;
                    break;
                }

                case IntentKind.Sell:
                {
                    if (Allowed(avatar, (int)Holder.Stand, null)) SalesStand.Sell(Company.Crew.At(player));
                    _dirty = true;
                    break;
                }

                case IntentKind.Buy:
                {
                    var runtime = GameRuntime.Instance;
                    var who = Company != null ? Company.Crew.At(player) : null;
                    if (runtime == null || who == null || string.IsNullOrEmpty(intent.Target)) break;

                    // A step on a machine is bought at that machine and not from across the yard.
                    if (intent.Target.StartsWith(Shop.LineMark))
                    {
                        var machine = Machine(intent.Target.Substring(Shop.LineMark.Length).Split('|')[0]);
                        if (machine == null || !Reaches(avatar, machine.X, machine.Z)) break;
                    }

                    string said;
                    Shop.Carry(runtime, who, intent.Target, out said);
                    if (!string.IsNullOrEmpty(said)) _host.Say(player, SaysOrder + said);

                    _dirty = true;
                    break;
                }

                case IntentKind.Haul:
                {
                    // Taking hold costs nothing and changes nothing. The host only notes who
                    // has what, so two people cannot push the same thing in two directions.
                    var machine = Machine(intent.Target);
                    var belt = BeltOf(intent.Target);
                    if (machine == null && belt == null) break;

                    bool taken = Pushed(machine) || Pushed(belt) ||
                                 (machine != null && Game.Machines.Held != null &&
                                  ReferenceEquals(Game.Machines.Held.Data, machine)) ||
                                 (belt != null && Game.Belts.Held != null &&
                                  ReferenceEquals(Game.Belts.Held.Data, belt));

                    if (taken)
                    {
                        Tell(Company.Crew.At(player), "haul.taken");
                        break;
                    }

                    if (machine != null) _hauling[player] = machine;
                    if (belt != null) _haulingBelt[player] = belt;
                    break;
                }

                case IntentKind.Settle:
                {
                    var belt = BeltOf(intent.Target);
                    if (belt != null)
                    {
                        Core.Production.Belt held;
                        if (!_haulingBelt.TryGetValue(player, out held) || !ReferenceEquals(held, belt))
                            break;

                        float bx, bz;
                        Game.Machines.Metres(intent.A, out bx, out bz);

                        float beltYaw = Core.Production.Factory.Quarter((intent.B & 0xFF) * 90f);
                        float height = ((intent.B >> 8) & 0xFFFF) / 100f;
                        int beltLevel = (intent.B >> 24) & 0xFF;

                        if (Reaches(avatar, bx, bz) &&
                            Game.Belts.Fits(GameRuntime.Instance, belt, bx, bz, beltYaw, height,
                                            beltLevel))
                        {
                            belt.X = bx;
                            belt.Z = bz;
                            belt.Level = beltLevel;
                            belt.Yaw = beltYaw;
                            belt.Height = height;
                            Company.Factory.Moved();
                        }
                        else Tell(Company.Crew.At(player), "haul.belt.notice");

                        _haulingBelt.Remove(player);
                        _dirty = true;
                        break;
                    }

                    var machine = Machine(intent.Target);
                    if (machine == null) break;

                    Core.Production.Machine mine;
                    if (!_hauling.TryGetValue(player, out mine) || !ReferenceEquals(mine, machine)) break;

                    float x, z;
                    Game.Machines.Metres(intent.A, out x, out z);
                    float yaw = Core.Production.Factory.Quarter((intent.B & 0xFF) * 90f);
                    int level = (intent.B >> 8) & 0xFF;

                    // Near the person who is putting it down, and only where it may stand.
                    if (Reaches(avatar, x, z) &&
                        Game.Machines.Fits(GameRuntime.Instance, machine, x, z, yaw, level))
                    {
                        machine.X = x;
                        machine.Z = z;
                        machine.Level = level;
                        machine.Yaw = yaw;
                        Company.Factory.Moved();
                    }
                    else Tell(Company.Crew.At(player), "haul.machine.notice");

                    _hauling.Remove(player);
                    _dirty = true;
                    break;
                }

                case IntentKind.Service:
                {
                    var machine = Machine(intent.Target);
                    if (machine != null && Reaches(avatar, machine.X, machine.Z)) machine.Service();
                    _dirty = true;
                    break;
                }

                case IntentKind.Scrap:
                {
                    var company = Company;
                    if (company == null) break;

                    var belt = BeltOf(intent.Target);
                    if (belt != null)
                    {
                        string scrapped;
                        string laid = belt.KindId;
                        if (Reaches(avatar, belt.X, belt.Z) && company.ScrapBelt(belt, out scrapped))
                            Scrapped(player, "@belt." + laid);
                        _dirty = true;
                        break;
                    }

                    var machine = Machine(intent.Target);
                    if (machine == null) break;
                    if (!Reaches(avatar, machine.X, machine.Z)) break;

                    string note, stood = machine.KindId;
                    if (company.Scrap(machine, out note)) Scrapped(player, "@machine." + stood);
                    else Tell(company.Crew.At(player), note);
                    _dirty = true;
                    break;
                }
            }
        }

        void Scrapped(int player, string what)
        {
            var who = Company.Crew.At(player);
            if (who != null) Announce(who, Lang.Pack("did.scrapped", who.Name, what));
        }

        /// <summary>A guest hands an order in. The money is everybody's, so everybody hears of it.</summary>
        void Deliver(int player, string id)
        {
            var runtime = GameRuntime.Instance;
            var order = Company.Orders.Find(id);
            var who = Company.Crew.At(player);
            if (runtime == null || order == null || who == null) return;

            var pay = new Core.Economy.Money(order.PayCents);
            if (!Company.Orders.Hand(id, Company, runtime.Content)) return;

            Announce(who, Lang.Pack("did.order", who.Name, pay));
        }

        /// <summary>A guest loads up at a landing in the wood, when they really stand at it.</summary>
        void Fetch(int player, RemoteAvatar avatar, string standId)
        {
            var who = Company.Crew.At(player);
            if (who == null) return;

            foreach (var landing in FindObjectsByType<ForestLanding>(FindObjectsSortMode.None))
            {
                if (landing.StandId != standId || !Near(avatar, landing)) continue;

                int took = ForestLanding.Load(Company, standId, who.Pack, Company.LimitFor(who));
                if (took > 0) Sounds.Play(Sounds.Tap, landing.transform.position, 0.6f);
                else Tell(who, "note.landing.none");
                return;
            }
        }

        /// <summary>
        /// Whether a guest stands close enough to touch this. Measured to the outside of the
        /// thing, because the middle of a frame saw is three metres from its end.
        /// </summary>
        static bool Near(RemoteAvatar avatar, IInteractable thing)
        {
            var body = thing as MonoBehaviour;
            if (avatar == null || body == null) return false;

            const float arm = Reach + 1.2f;
            var chest = avatar.transform.position + Vector3.up;

            foreach (var solid in body.GetComponentsInChildren<Collider>())
                if (solid.bounds.SqrDistance(chest) < arm * arm) return true;

            return (body.transform.position - chest).sqrMagnitude < arm * arm;
        }

        readonly Dictionary<int, Core.Production.Machine> _hauling =
            new Dictionary<int, Core.Production.Machine>();

        readonly Dictionary<int, Core.Production.Belt> _haulingBelt =
            new Dictionary<int, Core.Production.Belt>();

        /// <summary>The section a guest named, by its place in the list.</summary>
        static Core.Production.Belt BeltOf(string target)
        {
            const string mark = "belt_";
            if (string.IsNullOrEmpty(target) || !target.StartsWith(mark)) return null;

            int index;
            if (!int.TryParse(target.Substring(mark.Length), out index)) return null;

            var company = GameRuntime.Instance != null ? GameRuntime.Instance.Company : null;
            if (company == null || index < 0 || index >= company.Conveyors.Count) return null;

            return company.Conveyors.At(index);
        }

        /// <summary>
        /// The machine a guest named. The name is its place in the list, which is enough
        /// because a snapshot gives everybody the same list in the same order.
        /// </summary>
        public static Core.Production.Machine MachineOf(string target) => Machine(target);

        static Core.Production.Machine Machine(string target)
        {
            const string mark = "machine_";
            if (string.IsNullOrEmpty(target) || !target.StartsWith(mark)) return null;

            int index;
            if (!int.TryParse(target.Substring(mark.Length), out index)) return null;

            var company = GameRuntime.Instance != null ? GameRuntime.Instance.Company : null;
            if (company == null || index < 0 || index >= company.Factory.Count) return null;

            return company.Factory.At(index);
        }

        /// <summary>
        /// Whether the guest is close enough for this to be its own doing. Four metres, the
        /// same as at the crate: a message costs nothing to send, so the host measures.
        /// </summary>
        static bool Reaches(RemoteAvatar avatar, float x, float z)
        {
            if (avatar == null) return false;

            var at = avatar.transform.position;
            float dx = at.x - x;
            float dz = at.z - z;

            return dx * dx + dz * dz < 16f;
        }

        /// <summary>
        /// A guest moved something from one slot to another. The host checks that the guest is
        /// actually standing at the crate, because a message costs nothing to send.
        /// </summary>
        void Shift(int player, RemoteAvatar avatar, string target, int move, int count)
        {
            var company = Company;
            var member = company != null ? company.Crew.At(player) : null;
            if (member == null) return;

            int fromWhere = (move >> 24) & 0xF;
            int fromSlot = (move >> 16) & 0xFF;
            int toWhere = (move >> 8) & 0xF;
            int toSlot = move & 0xFF;

            // A machine box says which machine in the target, the others need no name.
            var machine = Machine(target);

            // They have already moved it on their own screen. Whatever comes of it here, both
            // sides go out again with the next picture.
            _picture.Again(PartOf(fromWhere));
            _picture.Again(PartOf(toWhere));

            if (!Allowed(avatar, fromWhere, machine) || !Allowed(avatar, toWhere, machine)) return;

            var from = Bag(company, member, fromWhere, machine);
            var to = Bag(company, member, toWhere, machine);
            if (from == null || to == null) return;

            bool intoPack = toWhere == (int)Holder.Pack;
            Transfers.Move(from, fromSlot, to, toSlot, count,
                           intoPack ? company.LimitFor(member) : 0f,
                           intoPack ? member.Pack : null);
        }

        /// <summary>Which piece of the picture a store travels in.</summary>
        static WorldState.Part PartOf(int where)
        {
            switch ((Holder)where)
            {
                case Holder.Store: return WorldState.Part.Store;
                case Holder.Pile: return WorldState.Part.Pile;
                case Holder.Stand: return WorldState.Part.Stand;
                case Holder.Ramp: return WorldState.Part.Ramp;
                case Holder.MachineIn:
                case Holder.MachineOut: return WorldState.Part.Machines;
                default: return WorldState.Part.Crew;
            }
        }

        static Inventory Bag(CompanyState company, CrewMember member, int where,
                             Core.Production.Machine machine)
        {
            switch ((Holder)where)
            {
                case Holder.Pack: return member.Pack.Items;
                case Holder.Store: return company.Store;
                case Holder.Pile: return company.Pile;
                case Holder.Stand: return company.Stand;
                case Holder.Ramp: return company.Ramp;
                case Holder.MachineIn: return machine != null ? machine.Input : null;
                case Holder.MachineOut: return machine != null ? machine.Output : null;
                default: return null;
            }
        }

        /// <summary>The crate is only open to somebody standing at it.</summary>
        static bool Allowed(RemoteAvatar avatar, int where, Core.Production.Machine machine)
        {
            if (where == (int)Holder.Pack) return true;
            if (avatar == null) return false;

            if (where == (int)Holder.MachineIn || where == (int)Holder.MachineOut)
                return machine != null && Reaches(avatar, machine.X, machine.Z);

            if (where == (int)Holder.Store) return Beside<Crate>(avatar, box => !box.IsPile);
            if (where == (int)Holder.Pile) return Beside<Crate>(avatar, box => box.IsPile);
            if (where == (int)Holder.Ramp) return Beside<ShippingRamp>(avatar);
            return Beside<SalesStand>(avatar);
        }

        static bool Beside<T>(RemoteAvatar avatar, System.Predicate<T> which = null) where T : MonoBehaviour
        {
            foreach (var place in FindObjectsByType<T>(FindObjectsSortMode.None))
                if ((which == null || which(place)) && (place.transform.position - avatar.transform.position).sqrMagnitude < 16f) return true;

            return false;
        }

        void EndHold(int player)
        {
            IHoldInteractable work;
            if (!_holding.TryGetValue(player, out work)) return;

            var avatar = Avatar(player);
            if (work != null && (work as MonoBehaviour) != null && avatar != null) work.EndHold(avatar.Actor);
            _holding.Remove(player);
            _dirty = true;
        }

        IInteractable LookingAt(RemoteAvatar avatar)
        {
            var head = avatar.Head;
            RaycastHit hit;
            if (!Physics.Raycast(head.position + head.forward * 0.15f, head.forward, out hit, Reach))
                return null;
            if (hit.transform.IsChildOf(avatar.transform)) return null;
            return hit.collider.GetComponentInParent<IInteractable>();
        }

        /// <summary>
        /// Everybody else's body and where it stands, for the core. A guest asks nothing here:
        /// the host counts the hands and sends the answer with the rest of the world.
        /// </summary>
        public void Standing(List<CrewMember> who, List<float> x, List<float> z)
        {
            foreach (var pair in _avatars)
            {
                var avatar = pair.Value;
                if (avatar == null || avatar.Member == null) continue;

                var at = avatar.transform.position;
                who.Add(avatar.Member);
                x.Add(at.x);
                z.Add(at.z);
            }
        }

        public void CollectFrames(List<PlayerFrame> into)
        {
            var player = Bootstrap.Player;
            if (player != null) into.Add(FrameOf(0, player));

            foreach (var pair in _avatars)
            {
                var avatar = pair.Value;
                if (avatar == null) continue;

                // The way they said it and not the way the body here has got to, or everybody
                // else would see a copy of a copy.
                var frame = avatar.Last;
                frame.Id = pair.Key;
                frame.HeldItem = null;
                frame.HeldWood = null;
                frame.HeldQuality = 0;

                var held = avatar.Member != null ? avatar.Member.Pack : null;
                if (held != null && held.HasSelection)
                {
                    frame.HeldItem = held.SelectedKey.ItemId;
                    frame.HeldWood = held.SelectedKey.WoodId;
                    frame.HeldQuality = (byte)held.SelectedKey.Quality;
                }

                frame.Working = _holding.ContainsKey(pair.Key);
                into.Add(frame);
            }
        }

        static PlayerFrame FrameOf(int seat, PlayerActor player)
        {
            var frame = new PlayerFrame
            {
                Id = seat,
                Stamp = Now,
                Swings = player.Swings,
                X = player.transform.position.x,
                Y = player.transform.position.y,
                Z = player.transform.position.z,
                Yaw = player.transform.eulerAngles.y,
                Pitch = player.Head != null ? player.Head.localEulerAngles.x : 0f
            };

            var pack = player.Carry != null ? player.Carry.Pack : null;
            if (pack != null && pack.HasSelection)
            {
                frame.HeldItem = pack.SelectedKey.ItemId;
                frame.HeldWood = pack.SelectedKey.WoodId;
                frame.HeldQuality = (byte)pack.SelectedKey.Quality;
            }

            frame.Working = Interactor.Holding != null;
            return frame;
        }

        /// <summary>Milliseconds on the clock of this computer.</summary>
        public static int Now => (int)(Time.unscaledTimeAsDouble * 1000.0);

        public bool WorldChanged
        {
            get
            {
                // Machines and belts run without anybody touching them. Those go out a few
                // times a second, a workshop that stands still once.
                var company = Company;
                bool runs = company != null && (company.Factory.Count > 0 ||
                                                company.Conveyors.Count > 0 || company.Hands.Count > 0);

                bool due = _dirty || Time.unscaledTime - _told >= (runs ? 0.3f : 1f);
                if (!due) return false;

                _dirty = false;
                _told = Time.unscaledTime;
                return true;
            }
        }

        float _told;

        /// <summary>Anything that changed the workshop. Cheap enough to call from anywhere.</summary>
        public static void Touch()
        {
            if (Instance != null) Instance._dirty = true;
        }

        readonly WorldPicture _picture = new WorldPicture();

        public void WriteWorld(NetWriter writer, bool all)
        {
            var company = Company;
            if (company == null)
            {
                writer.Byte(0);
                return;
            }

            writer.Byte(1);
            _picture.Write(company, writer, all);
        }

        public void WriteLive(NetWriter writer)
        {
            WriteHands(writer);
            WriteBenches(writer);
            WriteLathe(writer);
            WriteTrees(writer);
            WriteSounds(writer);
        }

        /// <summary>On the host: how many swings at trees came in from every seat.</summary>
        readonly Dictionary<int, int> _swings = new Dictionary<int, int>();

        /// <summary>
        /// Which slot everybody holds, and up to which pick and which swing the host has heard
        /// them.
        /// </summary>
        void WriteHands(NetWriter writer)
        {
            writer.Byte((byte)_avatars.Count);

            foreach (var pair in _avatars)
            {
                int heard, swings;
                _picked.TryGetValue(pair.Key, out heard);
                _swings.TryGetValue(pair.Key, out swings);
                var member = pair.Value != null ? pair.Value.Member : null;

                writer.Byte((byte)pair.Key);
                writer.Byte((byte)(member != null ? member.Pack.Selected : 0));
                writer.Int(heard);
                writer.Int(swings);
            }
        }

        void ReadHands(NetReader reader)
        {
            int count = reader.Byte();
            var me = Company != null ? Company.Crew.Me : null;

            for (int i = 0; i < count; i++)
            {
                int seat = reader.Byte();
                int slot = reader.Byte();
                int heard = reader.Int();
                int swings = reader.Int();

                if (me != null && seat == me.Seat) FellableTree.Answered(swings);

                // The host moves the hand on when a slot runs empty. That counts, unless a
                // pick of our own is still on its way.
                if (me != null && seat == me.Seat && heard == _picks) me.Pack.Selected = slot;
            }
        }

        readonly List<IHoldInteractable> _busy = new List<IHoldInteractable>();

        /// <summary>Every bench somebody works at: who, how far, and what the marker does.</summary>
        void WriteBenches(NetWriter writer)
        {
            _busy.Clear();
            foreach (var pair in _holding) if (pair.Value != null) _busy.Add(pair.Value);
            if (Interactor.Holding != null && !_busy.Contains(Interactor.Holding)) _busy.Add(Interactor.Holding);

            writer.Byte((byte)_busy.Count);

            for (int i = 0; i < _busy.Count; i++)
            {
                var station = _busy[i] as HandStation;

                writer.Text(NetThings.IdOf(_busy[i]));
                writer.Float(_busy[i].Progress);
                writer.Bool(station != null);
                if (station == null) continue;

                writer.Short((short)station.Seat);
                writer.Byte((byte)Mathf.Clamp(station.Bar.Level, 0, 255));
                writer.Float(station.Bar.Centre);
                writer.Bool(station.Side > 0);
                writer.Float(station.LastStroke);
                writer.Bool(station.Stuck);
                writer.Short((short)station.Made);
                writer.Int(station.Strokes);
                writer.Byte((byte)station.Round);
            }
        }

        /// <summary>On a guest: the benches that were busy a moment ago.</summary>
        readonly HashSet<HandStation> _followed = new HashSet<HandStation>();
        readonly HashSet<HandStation> _stillBusy = new HashSet<HandStation>();

        void ReadBenches(NetReader reader)
        {
            int count = reader.Byte();
            _progress.Clear();
            _stillBusy.Clear();

            for (int i = 0; i < count; i++)
            {
                string id = reader.Text();
                float progress = reader.Float();
                if (!string.IsNullOrEmpty(id)) _progress[id] = progress;
                if (!reader.Bool()) continue;

                int seat = reader.Short();
                int level = reader.Byte();
                float centre = reader.Float();
                int side = reader.Bool() ? 1 : -1;
                float stroke = reader.Float();
                bool stuck = reader.Bool();
                int made = reader.Short();
                int strokes = reader.Int();
                int round = reader.Byte();

                var station = NetThings.Find(id) as HandStation;
                if (station == null) continue;

                station.Mirror(seat, progress, level, centre, side, stroke, stuck, made, strokes, round);
                _stillBusy.Add(station);
            }

            foreach (var station in _followed)
                if (station != null && !_stillBusy.Contains(station))
                    station.Mirror(-1, 0f, 0, 0.5f, station.Side, 0f, false);

            _followed.Clear();
            _followed.UnionWith(_stillBusy);
        }

        /// <summary>A noise in the workshop, on its way to everybody who is not at this computer.</summary>
        struct Noise
        {
            public byte Name;
            public Vector3 At;
            public float Volume;
            public float Pitch;
            /// <summary>Whoever made it has heard it already, in the moment they made it.</summary>
            public sbyte By;
        }

        /// <summary>On the host: whose stroke is being worked through right now, minus one for none.</summary>
        int _quiet = -1;

        readonly List<Noise> _heard = new List<Noise>();

        void Hear(AudioClip clip, Vector3 at, float volume, float pitch)
        {
            if (_host == null || _host.CrewCount < 2 || _heard.Count >= 24) return;

            for (int i = 0; i < Sounds.Names.Length; i++)
            {
                if (!ReferenceEquals(Sounds.ByName(Sounds.Names[i]), clip)) continue;

                _heard.Add(new Noise { Name = (byte)i, At = at, Volume = volume, Pitch = pitch, By = (sbyte)_quiet });
                return;
            }
        }

        void WriteSounds(NetWriter writer)
        {
            writer.Byte((byte)_heard.Count);

            for (int i = 0; i < _heard.Count; i++)
            {
                writer.Byte(_heard[i].Name);
                writer.Small(_heard[i].At.x);
                writer.Small(_heard[i].At.y);
                writer.Small(_heard[i].At.z);
                writer.Small(_heard[i].Volume);
                writer.Small(_heard[i].Pitch);
                writer.Byte((byte)_heard[i].By);
            }

            _heard.Clear();
        }

        void ReadSounds(NetReader reader)
        {
            int count = reader.Byte();
            int me = Company != null ? Company.Crew.Me.Seat : -1;


            for (int i = 0; i < count; i++)
            {
                int name = reader.Byte();
                var at = new Vector3(reader.Small(), reader.Small(), reader.Small());
                float volume = reader.Small();
                float pitch = reader.Small();
                int by = (sbyte)reader.Byte();

                if (name < Sounds.Names.Length && (by < 0 || by != me))
                    Sounds.Here(Sounds.ByName(Sounds.Names[name]), at, volume, pitch);
            }
        }

        /// <summary>
        /// Only the trees somebody is actually chopping. A forest of two hundred would be a
        /// waste of a message, and a tree nobody touches has nothing to tell.
        /// </summary>
        void WriteTrees(NetWriter writer)
        {
            var trees = FellableTree.Touched;
            int count = Mathf.Min(trees.Count, 255);

            writer.Byte((byte)count);
            for (int i = 0; i < count; i++)
            {
                writer.Text(trees[i].NetId);
                writer.Float(trees[i].Health);
            }
        }

        void ReadTrees(NetReader reader)
        {
            int count = reader.Byte();
            for (int i = 0; i < count; i++)
            {
                string id = reader.Text();
                float health = reader.Float();

                var tree = NetThings.Find(id) as FellableTree;
                if (tree != null) tree.Mirror(health);
            }
        }

        /// <summary>
        /// Every bench with a piece in it, segment by segment, and nothing for an empty one.
        /// One byte per segment is finer than the band that decides whether a dowel is clean,
        /// so nobody loses a dowel to rounding.
        /// </summary>
        void WriteLathe(NetWriter writer)
        {
            var benches = Lathe.All;

            int count = 0;
            for (int i = 0; i < benches.Count; i++) if (benches[i].Job != null) count++;

            writer.Byte((byte)Mathf.Min(count, 255));

            int sent = 0;
            for (int i = 0; i < benches.Count && sent < 255; i++)
            {
                var job = benches[i].Job;
                if (job == null) continue;
                sent++;

                writer.Text(benches[i].NetId);
                writer.Short((short)benches[i].Seat);
                writer.Text(benches[i].WoodId);
                writer.Float(job.Tolerance);
                writer.Float(job.Depth);
                writer.Short((short)job.Torn);
                writer.Int(benches[i].Moves);

                writer.Byte((byte)job.Radius.Length);
                for (int k = 0; k < job.Radius.Length; k++)
                    writer.Byte((byte)Mathf.Clamp(Mathf.RoundToInt(job.Radius[k] * 255f), 0, 255));
            }
        }

        readonly float[] _radius = new float[64];

        /// <summary>The benches this guest draws a piece in, its own and everybody else's.</summary>
        readonly HashSet<Lathe> _watched = new HashSet<Lathe>();
        readonly HashSet<Lathe> _stillTurning = new HashSet<Lathe>();

        void ReadLathe(NetReader reader)
        {
            var company = Company;
            int me = company != null ? company.Crew.Me.Seat : -1;

            int count = reader.Byte();
            _stillTurning.Clear();

            for (int n = 0; n < count; n++)
            {
                string id = reader.Text();
                int seat = reader.Short();
                string wood = reader.Text();
                float band = reader.Float();
                float depth = reader.Float();
                int torn = reader.Short();
                int moves = reader.Int();

                // Read to the end even when there is no such bench here, the bytes of the
                // next entry sit behind them.
                int segments = reader.Byte();
                for (int i = 0; i < segments; i++)
                {
                    float value = reader.Byte() / 255f;
                    if (i < _radius.Length) _radius[i] = value;
                }

                var bench = NetThings.Find(id) as Lathe;
                if (bench == null) continue;

                // One went and the next one sat down between two messages.
                if (bench.Job != null && bench.Seat != seat) bench.Give();

                if (bench.Job == null) bench.Watch(wood, band, seat, seat == me);
                bench.Mirror(depth, _radius, torn, moves);
                _stillTurning.Add(bench);
            }

            // The host took the piece off, so the bench is free here too.
            foreach (var bench in _watched)
                if (bench != null && !_stillTurning.Contains(bench) && bench.Mirrored) bench.Give();

            _watched.Clear();
            _watched.UnionWith(_stillTurning);
        }

        // ---------------------------------------------------------------- guest side

        /// <summary>
        /// Called for the windows after every new picture, so nothing in the hand doubles. It is
        /// handed the pieces that came in.
        /// </summary>
        public static System.Action<int> Painted;

        /// <summary>Whether a store is in the picture that just came in.</summary>
        public static bool Came(int came, int where) => WorldState.Has(came, PartOf(where));

        public void Seated(int me, string companyName)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            // The own workshop is written and put away first. From here on everything that
            // comes in belongs to the host.
            runtime.Leave();
            _visiting = true;
            _arriving = true;
            _picks = 0;
            FellableTree.Forget();

            var company = Company;
            company.CompanyName = companyName;
            company.Crew.SitHere(me, "seat" + me, _name);
            Note(Lang.T("net.status.guest", companyName));
        }

        public void ReadWorld(NetReader reader)
        {
            var company = Company;
            if (reader.Byte() == 0 || company == null) return;

            int held = company.Crew.Me.Pack.Selected;
            int came = WorldState.Read(company, reader);

            if (_arriving)
            {
                // Another wood, another hall, other hands. The whole world is put up again.
                _arriving = false;
                Bootstrap.Rebuild();
                GameFlow.Begin();
                return;
            }

            company.Crew.Me.Pack.Selected = held;

            var player = Bootstrap.Player;
            if (player != null && player.Carry != null) player.Carry.Member = company.Crew.Me;

            // The host may have bought something that stands in the hall.
            if (WorldState.Has(came, WorldState.Part.Upgrades) || WorldState.Has(came, WorldState.Part.Forest))
                WorldBuilder.Fit(GameRuntime.Instance);

            var painted = Painted;
            if (painted != null) painted(came);
        }

        public void ReadLive(NetReader reader)
        {
            ReadHands(reader);
            ReadBenches(reader);
            ReadLathe(reader);
            ReadTrees(reader);
            ReadSounds(reader);
        }

        public void ShowOthers(List<PlayerFrame> frames, int me)
        {
            var seen = new HashSet<int>();

            for (int i = 0; i < frames.Count; i++)
            {
                var frame = frames[i];
                if (frame.Id == me) continue;

                seen.Add(frame.Id);
                var company = Company;
                var member = company != null ? company.Crew.At(frame.Id) : null;

                // Somebody the picture does not know yet gets a body with the next one.
                if (member == null) continue;

                var avatar = Avatar(frame.Id, member);
                if (avatar == null) continue;

                avatar.Member = member;
                avatar.Actor.Carry.Member = member;
                if (avatar.Name != member.Name) avatar.Rename(member.Name);
                avatar.Aim(frame);
            }

            var gone = new List<int>();
            foreach (var pair in _avatars) if (!seen.Contains(pair.Key)) gone.Add(pair.Key);
            for (int i = 0; i < gone.Count; i++)
            {
                if (_avatars[gone[i]] != null) Destroy(_avatars[gone[i]].gameObject);
                _avatars.Remove(gone[i]);
            }
        }

        public PlayerFrame MyFrame()
        {
            var player = Bootstrap.Player;
            return player != null ? FrameOf(_guest != null ? _guest.Me : 1, player) : new PlayerFrame();
        }

        public void Told(string line)
        {
            if (string.IsNullOrEmpty(line)) return;

            string said = line.Substring(1);

            if (line.StartsWith(SaysOrder)) Shop.Answered(said);
            else if (line.StartsWith(SaysVerdict)) Lathe.Tell(Lang.Unpack(said));
            else Remark.Say(Lang.Unpack(said));
        }

        /// <summary>
        /// A line for one person in the workshop, wherever they sit. Packed, so it is read in
        /// their language.
        /// </summary>
        public static void Tell(CrewMember who, string said)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null || string.IsNullOrEmpty(said)) return;

            if (who == null || ReferenceEquals(who, runtime.Company.Crew.Me))
                Remark.Say(Lang.Unpack(said));
            else if (Instance != null && Instance._host != null)
                Instance._host.Say(who.Seat, SaysRemark + said);
        }

        /// <summary>
        /// Tells everybody else what somebody just did with the money of all of them.
        /// </summary>
        public static void Announce(CrewMember who, string said)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null || !IsHost) return;

            var crew = runtime.Company.Crew.Members;
            for (int i = 0; i < crew.Count; i++)
                if (crew[i].Seat >= 0 && !ReferenceEquals(crew[i], who)) Tell(crew[i], said);
        }

        /// <summary>What a line from the host is about: a remark, a purchase or a dowel.</summary>
        const string SaysRemark = "r", SaysOrder = "o", SaysVerdict = "v";

        /// <summary>The host tells whoever was turning how it went.</summary>
        public static void Verdict(int seat, string line)
        {
            if (Instance == null || Instance._host == null || seat <= 0) return;
            Instance._host.Say(seat, SaysVerdict + line);
        }

        public void Dropped(string why)
        {
            // The client is still in the middle of a message. Going home comes right after.
            _sentHome = why;
        }

        // ---------------------------------------------------------------- bodies

        RemoteAvatar Avatar(int seat)
        {
            RemoteAvatar avatar;
            return _avatars.TryGetValue(seat, out avatar) ? avatar : null;
        }

        RemoteAvatar Avatar(int seat, CrewMember member)
        {
            var avatar = Avatar(seat);
            if (avatar != null) return avatar;
            if (seat < 0) return null;

            var company = Company;
            if (member == null && company != null) member = company.Crew.At(seat);
            if (member == null) return null;

            avatar = RemoteAvatar.Build(seat, member.Name, member, _crowd);
            _avatars[seat] = avatar;
            return avatar;
        }

        static void Note(string line)
        {
            var runtime = GameRuntime.Instance;
            if (runtime != null) runtime.Note(line);
            else Debug.Log(line);
        }
    }
}
