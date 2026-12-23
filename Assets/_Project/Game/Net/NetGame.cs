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
        public static bool Online => IsHost || IsGuest;

        /// <summary>How far the host lets a guest reach. The same as the local player's arm.</summary>
        public const float Reach = 3.4f;

        readonly Dictionary<int, RemoteAvatar> _avatars = new Dictionary<int, RemoteAvatar>();
        readonly Dictionary<int, IHoldInteractable> _holding = new Dictionary<int, IHoldInteractable>();
        readonly Dictionary<string, float> _progress = new Dictionary<string, float>();
        readonly List<PlayerFrame> _spare = new List<PlayerFrame>();

        NetHost _host;
        NetClient _guest;
        ITransport _wire;
        LoopbackTransport _fakeHost;
        readonly List<NetClient> _fakes = new List<NetClient>();
        readonly List<FakeCrew> _fakeWorlds = new List<FakeCrew>();

        Transform _crowd;
        bool _dirty = true;
        string _name = "Meister";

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
        }

        void OnDestroy()
        {
            Close();
            if (Instance == this) Instance = null;
        }

        // ---------------------------------------------------------------- lobby

        public void StartHosting(string name)
        {
            Close();
            _name = string.IsNullOrEmpty(name) ? "Meister" : name;

            var company = Company;
            if (company != null)
            {
                company.Crew.Me.Name = _name;
                company.Crew.ClearAll();
                company.Crew.Me.Seat = 0;
            }

            var transport = new TcpTransport();
            _host = new NetHost();
            _host.Start(transport, this);
            _wire = transport;

            Where = transport.JoinInfo;
            Code = LobbyCode.ForAddress(TcpTransport.Address(), TcpTransport.DefaultPort);
            Trouble = transport.State == LobbyState.Failed ? "Port belegt" : null;
            Note(Trouble == null
                ? Lang.T("note.net.open", Where, Code)
                : Lang.T("note.net", Trouble));
        }

        /// <summary>
        /// A lobby over Steam. Needs a running Steam client and the library, and says so when
        /// either is missing instead of taking the game down with it.
        /// </summary>
        public void StartHostingOnSteam(string name)
        {
            var steam = new SteamTransport();
            if (!steam.IsAvailable)
            {
                steam.Dispose();
                Trouble = SteamTransport.Missing;
                Note(Lang.T("note.net", Trouble));
                return;
            }

            Close();
            _name = string.IsNullOrEmpty(name) ? "Meister" : name;

            var company = Company;
            if (company != null)
            {
                company.Crew.Me.Name = _name;
                company.Crew.ClearAll();
                company.Crew.Me.Seat = 0;
            }

            _host = new NetHost();
            _host.Start(steam, this);
            _wire = steam;
            _steam = steam;
            Where = "Steam";
            Code = null;
            Note(Lang.T("note.net.steam"));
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
            _name = string.IsNullOrEmpty(name) ? "Geselle" : name;

            // An invitation names the lobby itself. It goes to Steam whatever it looks like,
            // because nobody types one of these by hand.
            bool invitation = !string.IsNullOrEmpty(where) &&
                              where.StartsWith(SteamTransport.LobbyPrefix,
                                               System.StringComparison.Ordinal);

            string clean = invitation ? where : LobbyCode.Clean(where);
            bool code = !invitation && LobbyCode.LooksLikeCode(where);

            if (invitation || (code && clean.Length == 8))
            {
                var steam = new SteamTransport();
                if (!steam.IsAvailable)
                {
                    steam.Dispose();
                    Trouble = SteamTransport.Missing;
                    Note(Lang.T("note.net", Trouble));
                    return;
                }

                _guest = new NetClient();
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
                    Trouble = "Der Code ergibt keine Adresse";
                    Note(Lang.T("note.net", Trouble));
                    return;
                }
                address = found + ":" + port;
            }

            var transport = new TcpTransport();
            _guest = new NetClient();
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
            _name = string.IsNullOrEmpty(name) ? "Meister" : name;

            var company = Company;
            if (company != null)
            {
                company.Crew.Me.Name = _name;
                company.Crew.ClearAll();
                company.Crew.Me.Seat = 0;
            }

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
                var world = new FakeCrew(Company, "Strohmann " + (_fakes.Count + 1));
                var client = new NetClient();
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

        public void Close()
        {
            for (int i = 0; i < _fakes.Count; i++) _fakes[i].Stop();
            _fakes.Clear();
            _fakeWorlds.Clear();
            _fakeHost = null;

            if (_guest != null) _guest.Stop();
            if (_host != null) _host.Stop();
            _guest = null;
            _host = null;
            _wire = null;
            _steam = null;
            _watching = null;
            Code = null;

            foreach (var avatar in _avatars.Values) if (avatar != null) Destroy(avatar.gameObject);
            _avatars.Clear();
            _holding.Clear();

            var company = Company;
            if (company != null)
            {
                company.Crew.ClearAll();
                company.Crew.Me.Seat = 0;
            }
        }

        public string Status()
        {
            if (IsHost)
            {
                // A Steam lobby only hands out its code once Steam has made it.
                if (_steam != null && !string.IsNullOrEmpty(_steam.JoinInfo)) Code = _steam.JoinInfo;

                string line = "Host auf " + Where;
                if (!string.IsNullOrEmpty(Code)) line += ", Code " + Code;
                line += ", " + _host.CrewCount + " in der Werkstatt";
                if (_fakes.Count > 0) line += ", davon " + _fakes.Count + " Strohmänner";
                return line;
            }

            if (_guest != null && _guest.Running)
                return (_guest.Seated ? "Gast bei " : "Verbinde mit ") + Where +
                       (_guest.Seated ? ", Platz " + _guest.Me : "");

            return Trouble != null ? "Nicht verbunden: " + Trouble : "Allein in der Werkstatt";
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            Invited();

            if (_host != null)
            {
                RunHolds(dt);
                _host.Update(dt);
            }

            for (int i = 0; i < _fakes.Count; i++)
            {
                _fakeWorlds[i].Wander(dt);
                _fakes[i].Update(dt);
            }

            if (_guest != null)
            {
                _guest.Update(dt);
                if (!_guest.Running && _guest.Trouble != null)
                {
                    Trouble = _guest.Trouble;
                    Note(Lang.T("note.net", Trouble));
                    _guest = null;
                }
            }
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
                string id = NetThings.IdOf(work);
                if (!string.IsNullOrEmpty(id)) _progress[id] = work.Progress;
                _dirty = true;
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
                return runtime != null && runtime.Content != null ? runtime.Content.Fingerprint : Lang.T("belt.empty");
            }
        }

        public string CompanyName => Company != null ? Company.CompanyName : "Holzwerkstatt";

        public void Accept(int player, string name, string look)
        {
            var company = Company;
            if (company == null) return;

            // A direct join has no Steam id, so the host files them under the name they gave.
            var member = company.Crew.Seat(player, "direkt:" + name, name);
            member.Appearance = look ?? "";
            Avatar(player, member);
            _dirty = true;
            Note("[Netz] " + name + " ist da");
        }

        public void Forget(int player)
        {
            var company = Company;

            // Their signs go with them. A sign is a word to the others, and somebody who left
            // the workshop has nothing more to say in it.
            if (company != null)
            {
                var who = company.Crew.At(player);
                if (who != null) company.Marks.Forget(who.Key);

                company.Crew.Clear(player);
            }

            var avatar = Avatar(player);
            if (avatar != null)
            {
                Note("[Netz] " + avatar.Name + " ist weg");
                Destroy(avatar.gameObject);
            }

            _avatars.Remove(player);
            _holding.Remove(player);
            _dirty = true;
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
                        Company.Orders.Hand(intent.Target.Substring(Noticeboard.HandMark.Length),
                                            Company, GameRuntime.Instance != null
                                                     ? GameRuntime.Instance.Content : null);
                        _dirty = true;
                        break;
                    }

                    // Somebody out in the wood loading up at a landing. It goes into their
                    // pack, not into the host's.
                    if (intent.Target != null && intent.Target.StartsWith(ForestLanding.LoadMark))
                    {
                        var who = Company.Crew.At(player) ?? Company.Crew.Me;

                        ForestLanding.Load(Company,
                                           intent.Target.Substring(ForestLanding.LoadMark.Length),
                                           who.Pack, Company.LimitFor(who));
                        _dirty = true;
                        break;
                    }

                    var thing = NetThings.Find(intent.Target) ?? LookingAt(avatar);
                    if (thing != null && thing.CanInteract(actor)) thing.Interact(actor);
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
                    if (section != null) section.Wrench(actor);
                    _dirty = true;
                    break;
                }

                case IntentKind.HoldBegin:
                {
                    var work = (NetThings.Find(intent.Target) ?? LookingAt(avatar)) as IHoldInteractable;
                    if (work == null) break;
                    EndHold(player);
                    work.BeginHold(actor);
                    _holding[player] = work;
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
                    _dirty = true;
                    break;

                case IntentKind.Drop:
                    actor.Carry.Drop();
                    _dirty = true;
                    break;

                case IntentKind.Stroke:
                {
                    var station = NetThings.Find(intent.Target) as HandStation;
                    if (station == null) break;
                    if (station.Move == HandStation.Motion.Pull) station.PullSide(intent.A);
                    else station.Beat();
                    _dirty = true;
                    break;
                }

                case IntentKind.Guide:
                {
                    var lathe = NetThings.Find(intent.Target) as Lathe;
                    if (lathe != null && lathe.Seat == player)
                        lathe.Guide(intent.A / 1000f, intent.B / 1000f);
                    _dirty = true;
                    break;
                }

                case IntentKind.Wheel:
                {
                    var lathe = NetThings.Find(intent.Target) as Lathe;
                    if (lathe != null && lathe.Seat == player) lathe.Turn(intent.A);
                    _dirty = true;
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
                    if (Allowed(avatar, (int)Holder.Stand, null)) SalesStand.Sell();
                    _dirty = true;
                    break;
                }

                case IntentKind.Buy:
                {
                    var company = Company;
                    var runtime = GameRuntime.Instance;
                    if (company == null || runtime == null) break;

                    // A machine is marked, because it is a thing and not an unlock.
                    if (intent.Target != null && intent.Target.StartsWith(Shop.MachineMark))
                    {
                        string kind = intent.Target.Substring(Shop.MachineMark.Length);
                        string bought;
                        company.TryBuyMachine(runtime.Content.Machine(kind), Game.Machines.Delivery.x,
                                              Game.Machines.Delivery.y, 0f, out bought);
                        _dirty = true;
                        break;
                    }

                    // Out in the wood: a collection point, and a harvester on it. Both are
                    // bought for one patch, so the mark carries the patch.
                    if (intent.Target != null && intent.Target.StartsWith(Shop.LandMark))
                    {
                        string note;
                        company.BuildLanding(intent.Target.Substring(Shop.LandMark.Length), out note);
                        WorldBuilder.Fit(runtime);
                        _dirty = true;
                        break;
                    }

                    if (intent.Target != null && intent.Target.StartsWith(Shop.HarvestMark))
                    {
                        string note;
                        company.BuyHarvester(intent.Target.Substring(Shop.HarvestMark.Length), out note);
                        WorldBuilder.Fit(runtime);
                        _dirty = true;
                        break;
                    }

                    if (intent.Target != null && intent.Target.StartsWith(Shop.RunMark))
                    {
                        var parts = intent.Target.Substring(Shop.RunMark.Length).Split('|');

                        float fx, fz, tx, tz;
                        if (parts.Length == 3 && BeltRun.Spot(parts[1], out fx, out fz) &&
                            BeltRun.Spot(parts[2], out tx, out tz))
                        {
                            string pulled;
                            bool taps = Game.Belts.Ends != null &&
                                        Game.Belts.Ends.Giving(fx, fz, Game.Belts.TableHeight) != null;

                            company.TryBuyBeltRun(runtime.Content.Belt(parts[0]), fx, fz, tx, tz,
                                                  Game.Belts.TableHeight, taps, out pulled);
                        }

                        _dirty = true;
                        break;
                    }

                    // A step on one machine, so the mark carries the machine and the line.
                    if (intent.Target != null && intent.Target.StartsWith(Shop.LineMark))
                    {
                        var parts = intent.Target.Substring(Shop.LineMark.Length).Split('|');

                        if (parts.Length == 2)
                        {
                            var machine = Machine(parts[0]);
                            string raised;
                            if (machine != null && Reaches(avatar, machine.X, machine.Z))
                                company.Raise(machine, parts[1], out raised);
                        }

                        _dirty = true;
                        break;
                    }

                    if (intent.Target != null && intent.Target.StartsWith(Shop.RoofMark))
                    {
                        var parts = intent.Target.Substring(Shop.RoofMark.Length).Split('|');

                        float rx, rz;
                        if (parts.Length == 2 && BeltRun.Spot(parts[1], out rx, out rz))
                        {
                            string raised;
                            company.Roof(parts[0], rx, rz, 0f, out raised);
                            WorldBuilder.Fit(runtime);
                        }

                        _dirty = true;
                        break;
                    }

                    if (intent.Target != null && intent.Target.StartsWith(Shop.LampMark))
                    {
                        var parts = intent.Target.Substring(Shop.LampMark.Length).Split('|');

                        float lx, lz;
                        if (parts.Length == 2 && BeltRun.Spot(parts[1], out lx, out lz))
                        {
                            string lit;
                            company.Light(parts[0], lx, lz, out lit);
                            WorldBuilder.Fit(runtime);
                        }

                        _dirty = true;
                        break;
                    }

                    if (intent.Target != null && intent.Target.StartsWith(Shop.BeltMark))
                    {
                        string kind = intent.Target.Substring(Shop.BeltMark.Length);
                        string bought;
                        company.TryBuyBelt(runtime.Content.Belt(kind), Game.Belts.Delivery.x,
                                           Game.Belts.Delivery.y, 0f, Game.Belts.TableHeight, out bought);
                        _dirty = true;
                        break;
                    }

                    if (intent.Target != null && intent.Target.StartsWith(Shop.WoodMark))
                    {
                        Shop.Deliver(runtime, intent.Target.Substring(Shop.WoodMark.Length));
                        _dirty = true;
                        break;
                    }

                    if (intent.Target != null && intent.Target.StartsWith(Shop.HireMark))
                    {
                        string kind = intent.Target.Substring(Shop.HireMark.Length);
                        company.Hands.Hire(runtime.Content.Crew(kind), company);
                        _dirty = true;
                        break;
                    }

                    if (intent.Target != null && intent.Target.StartsWith(Shop.FireMark))
                    {
                        company.Hands.Fire(intent.Target.Substring(Shop.FireMark.Length), company);
                        _dirty = true;
                        break;
                    }

                    // A post comes over as the hand and the machine it is put at.
                    if (intent.Target != null && intent.Target.StartsWith(Shop.SizeMark))
                    {
                        string rest = intent.Target.Substring(Shop.SizeMark.Length);
                        int cut = rest.IndexOf(':');
                        int which;

                        if (cut > 0 && int.TryParse(rest.Substring(0, cut), out which))
                            Shop.Turn(company, runtime.Content, which, rest.Substring(cut + 1));

                        _dirty = true;
                        break;
                    }

                    if (intent.Target != null && intent.Target.StartsWith(Shop.PostMark))
                    {
                        string rest = intent.Target.Substring(Shop.PostMark.Length);
                        int cut = rest.LastIndexOf(':');
                        int machine;

                        if (cut > 0 && int.TryParse(rest.Substring(cut + 1), out machine))
                            company.Hands.Post(rest.Substring(0, cut), machine, company);

                        _dirty = true;
                        break;
                    }

                    var def = runtime.Content.Upgrade(intent.Target);
                    if (def != null && company.TryBuyUpgrade(def, company.Crew.At(player)))
                        WorldBuilder.Fit(runtime);

                    _dirty = true;
                    break;
                }

                case IntentKind.Haul:
                {
                    // Taking hold costs nothing and changes nothing. The host only notes who
                    // has what, so two people cannot push the same thing in two directions.
                    var machine = Machine(intent.Target);
                    if (machine != null && !Carrying(machine, player)) _hauling[player] = machine;

                    var belt = BeltOf(intent.Target);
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
                        }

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
                    }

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
                        if (Reaches(avatar, belt.X, belt.Z)) company.ScrapBelt(belt, out scrapped);
                        _dirty = true;
                        break;
                    }

                    var machine = Machine(intent.Target);
                    if (machine == null) break;
                    if (!Reaches(avatar, machine.X, machine.Z)) break;

                    string note;
                    company.Scrap(machine, out note);
                    _dirty = true;
                    break;
                }
            }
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

        /// <summary>Whether somebody else is already pushing this one around.</summary>
        bool Carrying(Core.Production.Machine machine, int except)
        {
            foreach (var pair in _hauling)
                if (pair.Key != except && ReferenceEquals(pair.Value, machine)) return true;

            return false;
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

            if (!Allowed(avatar, fromWhere, machine) || !Allowed(avatar, toWhere, machine)) return;

            var from = Bag(company, member, fromWhere, machine);
            var to = Bag(company, member, toWhere, machine);
            if (from == null || to == null) return;

            bool intoPack = toWhere == (int)Holder.Pack;
            Transfers.Move(from, fromSlot, to, toSlot, count,
                           intoPack ? company.LimitFor(member) : 0f,
                           intoPack ? member.Pack : null);
        }

        static Inventory Bag(CompanyState company, CrewMember member, int where,
                             Core.Production.Machine machine)
        {
            switch ((Holder)where)
            {
                case Holder.Pack: return member.Pack.Items;
                case Holder.Store: return company.Store;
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

            var all = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                bool right;

                if (where == (int)Holder.Store) right = all[i] is Crate;
                else if (where == (int)Holder.Ramp) right = all[i] is ShippingRamp;
                else right = all[i] is SalesStand;

                if (!right) continue;
                if ((all[i].transform.position - avatar.transform.position).sqrMagnitude < 16f) return true;
            }

            return false;
        }

        void EndHold(int player)
        {
            IHoldInteractable work;
            if (!_holding.TryGetValue(player, out work)) return;

            var avatar = Avatar(player);
            if (work != null && (work as MonoBehaviour) != null && avatar != null) work.EndHold(avatar.Actor);
            _holding.Remove(player);

            string id = NetThings.IdOf(work);
            if (!string.IsNullOrEmpty(id)) _progress[id] = 0f;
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

                var frame = new PlayerFrame
                {
                    Id = pair.Key,
                    X = avatar.transform.position.x,
                    Y = avatar.transform.position.y,
                    Z = avatar.transform.position.z,
                    Yaw = avatar.transform.eulerAngles.y,
                    Pitch = avatar.Head != null ? avatar.Head.localEulerAngles.x : 0f
                };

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

            frame.Working = Interactor.HoldProgress > 0f;
            return frame;
        }

        public bool WorldChanged
        {
            get
            {
                bool was = _dirty;
                _dirty = false;

                // Work that moves by itself has to go out every tick, otherwise a guest sees a
                // beat that stands still and a piece that does not get thinner.
                return was || Lathe.Busy || FellableTree.Busy > 0;
            }
        }

        /// <summary>Anything that changed the workshop. Cheap enough to call from anywhere.</summary>
        public static void Touch()
        {
            if (Instance != null) Instance._dirty = true;
        }

        public void WriteWorld(NetWriter writer)
        {
            var company = Company;
            if (company == null)
            {
                writer.Byte(0);
                return;
            }

            writer.Byte(1);
            WorldState.Write(company, writer);

            writer.Byte((byte)Mathf.Min(_progress.Count, 255));
            int sent = 0;
            foreach (var pair in _progress)
            {
                if (sent++ >= 255) break;
                writer.Text(pair.Key);
                writer.Float(pair.Value);
            }

            WriteLathe(writer);
            WriteTrees(writer);
        }

        /// <summary>
        /// Only the trees somebody is actually chopping. A forest of two hundred would be a
        /// waste of a message, and a tree nobody touches has nothing to tell.
        /// </summary>
        void WriteTrees(NetWriter writer)
        {
            var trees = Object.FindObjectsByType<FellableTree>(FindObjectsSortMode.None);

            int count = 0;
            for (int i = 0; i < trees.Length; i++) if (trees[i].Started) count++;

            writer.Byte((byte)Mathf.Min(count, 255));
            int sent = 0;
            for (int i = 0; i < trees.Length && sent < 255; i++)
            {
                if (!trees[i].Started) continue;
                sent++;

                writer.Text(trees[i].NetId);
                writer.Byte((byte)Mathf.Clamp(trees[i].Bar.Level, 0, 255));
                writer.Byte((byte)Mathf.Clamp(Mathf.RoundToInt(trees[i].Bar.Phase * 255f), 0, 255));
                writer.Float(trees[i].Health);
            }
        }

        void ReadTrees(NetReader reader)
        {
            int count = reader.Byte();
            for (int i = 0; i < count; i++)
            {
                string id = reader.Text();
                int level = reader.Byte();
                float phase = reader.Byte() / 255f;
                float health = reader.Float();

                var tree = NetThings.Find(id) as FellableTree;
                if (tree != null) tree.Mirror(level, phase, health, true);
            }
        }

        /// <summary>
        /// The piece on the lathe, segment by segment. One byte per segment is finer than the
        /// band that decides whether a dowel is clean, so nobody loses a dowel to rounding.
        /// </summary>
        /// <summary>
        /// Every bench with a piece in it, the way the trees go: one entry each, nothing for an
        /// empty bench. A workshop has two benches once the second one is bought, and a guest
        /// has to be told which one it is looking at.
        /// </summary>
        void WriteLathe(NetWriter writer)
        {
            var benches = Object.FindObjectsByType<Lathe>(FindObjectsSortMode.None);

            int count = 0;
            for (int i = 0; i < benches.Length; i++) if (benches[i].Job != null) count++;

            writer.Byte((byte)Mathf.Min(count, 255));

            int sent = 0;
            for (int i = 0; i < benches.Length && sent < 255; i++)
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

                writer.Byte((byte)job.Radius.Length);
                for (int k = 0; k < job.Radius.Length; k++)
                    writer.Byte((byte)Mathf.Clamp(Mathf.RoundToInt(job.Radius[k] * 255f), 0, 255));
            }
        }

        readonly float[] _radius = new float[64];

        /// <summary>The bench this guest is drawing, which is the one it works at.</summary>
        Lathe _watching;

        void ReadLathe(NetReader reader)
        {
            var company = Company;
            int me = company != null ? company.Crew.Me.Seat : -1;

            int count = reader.Byte();
            bool mineIsIn = false;

            for (int n = 0; n < count; n++)
            {
                string id = reader.Text();
                int seat = reader.Short();
                string wood = reader.Text();
                float band = reader.Float();
                float depth = reader.Float();
                int torn = reader.Short();

                // Read to the end even when this bench is none of our business, the bytes of
                // the next entry sit behind them.
                int segments = reader.Byte();
                for (int i = 0; i < segments; i++)
                {
                    float value = reader.Byte() / 255f;
                    if (i < _radius.Length) _radius[i] = value;
                }

                if (_watching != null && _watching.NetId == id) mineIsIn = true;
                if (seat != me) continue;

                var bench = NetThings.Find(id) as Lathe;
                if (bench == null) continue;

                if (bench.Job == null) bench.Watch(wood, band, seat);
                bench.Mirror(depth, _radius, torn, true);

                _watching = bench;
                mineIsIn = true;
            }

            // The host took the piece off, so the bench is free here too.
            if (_watching != null && !mineIsIn)
            {
                if (_watching.Mirrored && _watching.Job != null) _watching.Give();
                _watching = null;
            }
        }

        // ---------------------------------------------------------------- guest side

        public void Seated(int me, string companyName)
        {
            var company = Company;
            if (company == null) return;

            company.CompanyName = companyName;
            company.Crew.SitHere(me, "direkt:" + _name, _name);
            Note("[Netz] Aufgenommen als Platz " + me + " in " + companyName);
        }

        public void ReadWorld(NetReader reader)
        {
            var company = Company;
            if (reader.Byte() == 0 || company == null) return;

            WorldState.Read(company, reader);

            // The host may have bought something that stands in the hall.
            WorldBuilder.Fit(GameRuntime.Instance);

            int stations = reader.Byte();
            _progress.Clear();
            for (int i = 0; i < stations; i++)
            {
                string id = reader.Text();
                float value = reader.Float();
                if (!string.IsNullOrEmpty(id)) _progress[id] = value;
            }

            ReadLathe(reader);
            ReadTrees(reader);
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
                var avatar = Avatar(frame.Id, member);
                if (avatar == null) continue;

                if (member != null && avatar.Name != member.Name) avatar.Rename(member.Name);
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

            // The host only ever says something about our own work, so it belongs on our bench.
            Lathe.Tell(line);
        }

        /// <summary>The host tells whoever was turning how it went.</summary>
        public static void Verdict(int seat, string line)
        {
            if (Instance == null || Instance._host == null || seat <= 0) return;
            Instance._host.Say(seat, line);
        }

        public void Dropped(string why)
        {
            Trouble = why;
            foreach (var avatar in _avatars.Values) if (avatar != null) Destroy(avatar.gameObject);
            _avatars.Clear();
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
            if (member == null && company != null) member = company.Crew.Seat(seat, "platz" + seat, "Geselle");

            avatar = RemoteAvatar.Build(seat, member != null ? member.Name : "Geselle", member, _crowd);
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
