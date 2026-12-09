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
            Trouble = transport.State == LobbyState.Failed ? "Port belegt" : null;
            Note(Trouble == null ? "[Netz] Werkstatt offen für " + Where : "[Netz] " + Trouble);
        }

        public void JoinAt(string address, string name)
        {
            Close();
            _name = string.IsNullOrEmpty(name) ? "Geselle" : name;

            var transport = new TcpTransport();
            _guest = new NetClient();
            _guest.Start(transport, this, _name, address);
            _wire = transport;
            Where = address;
            Note("[Netz] Klopfe an bei " + address);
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

            Note("[Netz] " + _fakes.Count + " Strohmänner in der Werkstatt");
        }

        public void SetLag(double seconds, double loss)
        {
            if (_fakeHost != null)
            {
                _fakeHost.Lag = seconds;
                _fakeHost.Loss = loss;
            }

            Note("[Netz] Verzögerung " + (seconds * 1000.0) + " ms, Verlust " + (loss * 100.0) + " Prozent");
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
                string line = "Host auf " + Where + ", " + _host.CrewCount + " in der Werkstatt";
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
                    Note("[Netz] " + Trouble);
                    _guest = null;
                }
            }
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
                return runtime != null && runtime.Content != null ? runtime.Content.Fingerprint : "leer";
            }
        }

        public string CompanyName => Company != null ? Company.CompanyName : "Holzwerkstatt";

        public void Accept(int player, string name)
        {
            var company = Company;
            if (company == null) return;

            // A direct join has no Steam id, so the host files them under the name they gave.
            var member = company.Crew.Seat(player, "direkt:" + name, name);
            Avatar(player, member);
            _dirty = true;
            Note("[Netz] " + name + " ist da");
        }

        public void Forget(int player)
        {
            var company = Company;
            if (company != null) company.Crew.Clear(player);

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
                    var thing = NetThings.Find(intent.Target) ?? LookingAt(avatar);
                    if (thing != null && thing.CanInteract(actor)) thing.Interact(actor);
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
                    EndHold(player);
                    break;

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

                case IntentKind.Buy:
                {
                    var company = Company;
                    var runtime = GameRuntime.Instance;
                    if (company == null || runtime == null) break;
                    var def = runtime.Content.Upgrade(intent.Target);
                    if (def != null) company.TryBuyUpgrade(def);
                    _dirty = true;
                    break;
                }
            }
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
                return was;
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

            int stations = reader.Byte();
            _progress.Clear();
            for (int i = 0; i < stations; i++)
            {
                string id = reader.Text();
                float value = reader.Float();
                if (!string.IsNullOrEmpty(id)) _progress[id] = value;
            }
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
