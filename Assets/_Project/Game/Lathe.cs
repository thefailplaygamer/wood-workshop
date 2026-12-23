using System.Collections.Generic;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Minigames;
using WoodWorkshop.Net;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The lathe. A blank spins, the chisel rides at a depth you set and takes off everything
    /// above it while it travels. Sideways mouse sweeps along the blank, forward and back sets
    /// how deep the chisel sits.
    ///
    /// The rules live in LatheJob. This only turns mouse movement into cuts.
    /// </summary>
    public sealed class Lathe : MonoBehaviour, IInteractable, INetThing
    {
        /// <summary>
        /// Set when the world is built. The first bench keeps the plain name, a second one gets
        /// its own, and intents from a guest find the right bench by it.
        /// </summary>
        public string NetId { get; set; } = "lathe";

        /// <summary>How far one unit of mouse travel moves the chisel along the blank.</summary>
        public float CursorSpeed = 0.028f;
        /// <summary>How much wood one unit of mouse travel takes off.</summary>
        public float Removal = 0.021f;
        /// <summary>
        /// One notch of the wheel, one cut stage deeper. Deliberate steps, because a depth that
        /// drifts with every hand movement puts the wobble of your arm into the wood.
        /// </summary>
        public float DepthStep = 0.05f;

        /// <summary>Where a cancelled blank is put down. Set when the world is built.</summary>
        public Transform OutputPoint;

        public static Lathe Active { get; private set; }

        /// <summary>True while anybody anywhere has a piece in a bench.</summary>
        public static bool Busy => _busy > 0;

        static int _busy;

        /// <summary>
        /// Counted per bench and not as one flag, because with two benches one of them
        /// finishing would otherwise declare the other one free.
        /// </summary>
        bool _counted;
        public static string Verdict { get; private set; }
        public static float VerdictTime { get; private set; }

        public LatheJob Job { get; private set; }
        public float Cursor { get; private set; }
        public string WoodId { get; private set; }
        /// <summary>When this piece was chucked up, so the help can fade out by itself.</summary>
        public float Since { get; private set; }

        public string Prompt(PlayerActor actor)
        {
            if (Active == this) return null;
            if (Job != null) return Lang.T("prompt.taken", Lang.T("station.lathe"));
            if (Holding(actor)) return Lang.T("prompt.lathe");
            return Lang.T("prompt.lathe.needs");
        }

        /// <summary>
        /// One piece per bench and one bench per person. Whether somebody else is at another
        /// bench is nobody's business here.
        /// </summary>
        public bool CanInteract(PlayerActor actor) =>
            Job == null && Holding(actor) && (actor == null || !actor.IsLocal || Active == null);

        public void Interact(PlayerActor actor) => Begin(actor);

        static bool Holding(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (actor == null || runtime == null) return false;

            var pack = actor.Pack ?? runtime.Company.Pack;
            return pack != null && pack.HasSelection && pack.SelectedKey.ItemId == "blank";
        }

        PlayerActor _user;
        /// <summary>True on a guest, where this bench only shows what the host is turning.</summary>
        bool _mirror;

        /// <summary>Whose piece is on the bench, or minus one when it is free.</summary>
        public int Seat { get; private set; } = -1;

        /// <summary>True when this bench only shows what somebody else is turning.</summary>
        public bool Mirrored => _mirror;

        /// <summary>Every bench there is, so nobody has to search the whole world for them.</summary>
        public static readonly List<Lathe> All = new List<Lathe>();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>
        /// Cuts and notches since the piece was chucked up: sent on a guest, heard on the host.
        /// </summary>
        public int Moves { get; private set; }

        /// <summary>On a guest: the host has said that this is really our piece.</summary>
        bool _known;

        public void Begin(PlayerActor actor)
        {
            if (Job == null && !Holding(actor)) return;

            // One bench, one piece. The second person has to wait, here as in the workshop.
            if (Job != null) return;

            var runtime = GameRuntime.Instance;
            _user = actor;
            _mirror = false;
            WoodId = (actor.Pack ?? runtime.Company.Pack).SelectedKey.WoodId;
            Seat = SeatOf(actor);
            actor.Carry.Consume();

            Job = new LatheJob(24, 1f, 0.45f, Band(runtime));
            Wake();
            Since = Time.time;
            Cursor = 0.5f;
            Still();

            BuildBlank();

            // Only the person sitting here gets the window, the camera and the mouse.
            if (actor.IsLocal) Look();

            _chips = Chips.Build(transform.parent, _centre, WoodId);
            _hiss = Sounds.Loop(Sounds.Chisel, _centre, transform.parent);
            Sounds.Play(Sounds.Spin, _centre);
        }

        /// <summary>
        /// On a guest: sits down at the bench in the same moment as asking for it. The host
        /// clears it again when somebody else was quicker.
        /// </summary>
        public void Ahead(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || !CanInteract(actor)) return;

            Watch((actor.Pack ?? runtime.Company.Pack).SelectedKey.WoodId, Band(runtime),
                  SeatOf(actor), true);
            _known = false;
            Sounds.Play(Sounds.Spin, _centre);
        }

        /// <summary>A steady hand widens the band that counts as finished.</summary>
        static float Band(GameRuntime runtime) =>
            0.07f * runtime.Company.Multiplier("lathe_band", runtime.Content);

        /// <summary>
        /// On a guest: the host says there is a piece in this bench. When it is our own, the
        /// window and the view come with it.
        /// </summary>
        public void Watch(string woodId, float band, int seat, bool mine)
        {
            if (Job != null) return;

            _user = mine ? Bootstrap.Player : null;
            _mirror = true;
            _known = true;
            WoodId = woodId;
            Seat = seat;
            Job = new LatheJob(24, 1f, 0.45f, band);
            Wake();
            Since = Time.time;
            Cursor = 0.5f;
            Still();

            BuildBlank();
            if (mine) Look();

            _chips = Chips.Build(transform.parent, _centre, WoodId);
            _hiss = Sounds.Loop(Sounds.Chisel, _centre, transform.parent);
        }

        void Look()
        {
            Active = this;
            InputGate.Mode = InputGate.State.Minigame;
            TakeCamera();
        }

        static int SeatOf(PlayerActor actor)
        {
            if (actor == null) return -1;
            var member = actor.Carry != null ? actor.Carry.Member : null;
            return member != null ? member.Seat : 0;
        }

        const float BlankLength = 0.62f;
        const float BlankRadius = 0.05f;

        Transform _blank;
        Transform[] _rings;
        Transform _chisel;
        Transform _camera;
        Transform _cameraHome;
        ParticleSystem _chips;
        AudioSource _hiss;
        Vector3 _centre;

        /// <summary>
        /// The blank is a row of thin discs, one per segment of the job. That way the wood on
        /// the bench really does get thinner where the chisel went, instead of a bar on a panel
        /// standing in for it.
        /// </summary>
        void BuildBlank()
        {
            _centre = transform.position + Vector3.up * 0.58f;

            var runtime = GameRuntime.Instance;
            var wood = runtime != null ? runtime.Content.Wood(WoodId) : null;
            var material = wood != null ? Materials.FromHex("wood_" + wood.Id, wood.ColorHex) : Materials.Wood;

            var holder = new GameObject("Rohling").transform;
            holder.SetParent(transform.parent, true);
            holder.position = _centre;
            holder.rotation = Quaternion.identity;
            _blank = holder;

            int count = Job.Radius.Length;
            _rings = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(ring.GetComponent<Collider>());
                ring.name = "Scheibe";
                ring.transform.SetParent(holder, false);
                ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                ring.transform.localPosition =
                    new Vector3(0f, 0f, -BlankLength / 2f + (i + 0.5f) * BlankLength / count);
                ring.GetComponent<Renderer>().sharedMaterial = material;
                _rings[i] = ring.transform;
            }

            var chisel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(chisel.GetComponent<Collider>());
            chisel.name = "Beitel";
            chisel.transform.SetParent(transform.parent, true);
            chisel.transform.localScale = new Vector3(0.22f, 0.025f, 0.025f);
            chisel.GetComponent<Renderer>().sharedMaterial = Materials.Metal;
            _chisel = chisel.transform;
        }

        void ShowBlank()
        {
            if (_blank == null || Job == null) return;

            _blank.Rotate(Vector3.forward, 1100f * Time.deltaTime, Space.Self);

            int count = Job.Radius.Length;
            float slice = BlankLength / count / 2f;
            for (int i = 0; i < count; i++)
            {
                float r = Job.Radius[i] * BlankRadius;
                _rings[i].localScale = new Vector3(r * 2f, slice, r * 2f);
            }

            if (_chisel != null)
            {
                float lift = Job.Depth * BlankRadius + 0.012f;
                _chisel.position = _centre +
                    new Vector3(0.16f, -lift, Cursor * BlankLength - BlankLength / 2f);
            }
        }

        /// <summary>The chisel only sings while it cuts, and harder the more it takes.</summary>
        void Hiss(float taken, float travel)
        {
            if (_hiss == null) return;

            float want = taken > 0f ? Mathf.Clamp(0.3f + taken * 30f, 0f, 1f) : 0f;
            _hiss.volume = Mathf.Lerp(_hiss.volume, want * Sounds.LevelOf(Sounds.Chisel), 14f * Time.deltaTime);
            _hiss.pitch = 0.85f + Mathf.Clamp01(travel * 0.05f) * 0.5f;
        }

        /// <summary>Chips fly where the chisel bites, and only while it really takes something.</summary>
        void Spray(float taken)
        {
            if (_chips == null || _chisel == null || taken <= 0f) return;

            _chips.transform.position = _chisel.position + new Vector3(-0.1f, 0.01f, 0f);
            int count = Mathf.Clamp(Mathf.RoundToInt(taken * 900f), 1, 14);
            _chips.Emit(count);
        }

        void ClearBlank()
        {
            if (_blank != null) Destroy(_blank.gameObject);
            if (_chisel != null) Destroy(_chisel.gameObject);
            if (_chips != null) Destroy(_chips.gameObject);
            if (_hiss != null) Destroy(_hiss.gameObject);
            _blank = null;
            _chisel = null;
            _rings = null;
            _chips = null;
            _hiss = null;
        }

        /// <summary>Puts the view on the work and gives it back untouched afterwards.</summary>
        void TakeCamera()
        {
            var cam = Camera.main;
            if (cam == null) return;

            _camera = cam.transform;
            _cameraHome = _camera.parent;
            _camera.SetParent(null, true);
            _camera.position = _centre + new Vector3(0.72f, 0.40f, -0.12f);
            _camera.rotation = Quaternion.LookRotation(_centre - _camera.position);
        }

        void ReturnCamera()
        {
            if (_camera == null) return;

            _camera.SetParent(_cameraHome, false);
            _camera.localPosition = Vector3.zero;
            _camera.localRotation = Quaternion.identity;
            _camera = null;
            _cameraHome = null;
        }

        /// <summary>
        /// Hand movement since the last cut. The chisel cuts sixty times a second at most, so
        /// a guest with a fast screen does not send a message for every picture it draws.
        /// </summary>
        float _sideways, _travel, _step;
        int _notches;

        const float Step = 1f / 60f;

        /// <summary>
        /// The two numbers of a cut are rounded before anybody cuts with them. Host and guest
        /// then cut with the very same ones and end up with the very same wood.
        /// </summary>
        const float Fine = 100000f;

        void Still()
        {
            _sideways = _travel = _step = 0f;
            _notches = 0;
            Moves = 0;
        }

        void Update()
        {
            if (Job == null) return;

            // Somebody else got the bench, or the message never got through.
            if (_mirror && !_known && Time.time - Since > 3f) { Give(); return; }

            if (Active == this) Drive();
            if (Job == null) return;

            ShowBlank();

            // Whether a piece is done is for the host to say. A guest waits for it.
            if (!_mirror && (Job.Broken || Job.Done)) Finish();
        }

        void Drive()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_mirror) NetGame.Ask(IntentKind.HoldEnd, NetId);
                else Give();
                return;
            }

            // Wheel forward sets the chisel one stage deeper, wheel back lifts it. The depth
            // line is what makes a straight dowel possible: it never cuts below itself, so the
            // wood ends up as even as the line was steady.
            float wheel = Input.GetAxisRaw("Mouse ScrollWheel");
            Move(Input.GetAxisRaw("Mouse X"), Mathf.Abs(wheel) > 0.0001f ? (int)Mathf.Sign(wheel) : 0);

            _step += Time.deltaTime;
            if (_step < Step) return;
            _step = 0f;

            int turn = _notches > 0 ? 1 : -1;
            for (; _notches != 0; _notches -= turn)
            {
                Notch(turn);
                if (_mirror) Send(IntentKind.Wheel, turn, 0);
            }

            float at = Mathf.Clamp(Cursor + _sideways * CursorSpeed, -Job.Overrun, 1f + Job.Overrun);
            int where = Mathf.RoundToInt(at * Fine);
            int far = Mathf.RoundToInt(_travel * Fine);
            float travel = far / Fine;
            _sideways = _travel = 0f;

            if (far > 0)
            {
                Cursor = where / Fine;
                Cut(travel);
                if (_mirror) Send(IntentKind.Guide, where, far);
            }

            float taken = far > 0 ? Job.LastTaken : 0f;
            Spray(taken);
            Hiss(taken, travel);
        }

        /// <summary>A hand on the chisel. The mouse and the rehearsal both come through here.</summary>
        public void Move(float sideways, int notches)
        {
            _sideways += sideways;
            _travel += Mathf.Abs(sideways);
            _notches += notches;
        }

        /// <summary>The same movement goes to the host, who cuts the real piece with it.</summary>
        void Send(IntentKind kind, int a, int b)
        {
            Moves++;
            NetGame.Ask(kind, NetId, a, b);
        }

        void Notch(int direction) => Job.SetDepth(Job.Depth - Mathf.Sign(direction) * DepthStep);

        void Cut(float travel)
        {
            Job.Cut(Cursor, travel * Removal * Sharpness() / Hardness());

            // The chisel goes blunt by the metre, not by the dowel.
            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            var wood = runtime.Content.Wood(WoodId);
            runtime.Company.Worked("lathe_speed", runtime.Content, travel,
                                   wood != null ? wood.Hardness : 1f, Who(_user));
        }

        static CrewMember Who(PlayerActor actor) =>
            actor != null && actor.Carry != null ? actor.Carry.Member : null;

        /// <summary>A guest pulled the chisel. Same movement, same cut, on the host's wood.</summary>
        public void Guide(int where, int far)
        {
            if (Job == null || _mirror) return;

            Moves++;
            Cursor = Mathf.Clamp(where / Fine, -Job.Overrun, 1f + Job.Overrun);
            if (far > 0) Cut(far / Fine);
        }

        /// <summary>One notch of a guest's wheel.</summary>
        public void Turn(int direction)
        {
            if (Job == null || _mirror || direction == 0) return;

            Moves++;
            Notch(direction);
        }

        /// <summary>Takes the piece off the bench unfinished and gives it back.</summary>
        public void Give()
        {
            if (Job == null) return;

            string wood = WoodId;
            bool mine = !_mirror;
            int seat = Seat;
            var user = _user;
            Stop();

            if (mine)
            {
                Hand(user, new ItemKey("blank", wood), 1);
                Report(seat, "lathe.stopped");
            }
        }

        /// <summary>
        /// The verdict goes to whoever turned the piece. On a guest's piece that is a line over
        /// the wire, on our own it is the bench in front of us.
        /// </summary>
        void Report(int seat, string text)
        {
            if (seat > 0)
            {
                NetGame.Verdict(seat, text);
                var runtime = GameRuntime.Instance;
                if (runtime != null) runtime.Note(Lang.T("note.lathe", Lang.Unpack(text)));
                return;
            }

            Say(Lang.Unpack(text));
        }

        /// <summary>
        /// On a guest: the state of the piece as the host sees it. Our own piece is ahead of
        /// that as long as the host has not heard every cut, and the same afterwards.
        /// </summary>
        public void Mirror(float depth, float[] radius, int torn, int moves = 0)
        {
            if (Job == null || !_mirror) return;

            _known = true;
            if (Active == this && (moves != Moves || Job.Same(depth, radius, torn))) return;
            Job.Overwrite(depth, radius, torn);
        }

        Vector3 Drop() => OutputPoint != null
            ? OutputPoint.position
            : transform.position + transform.forward * 0.9f + Vector3.up * 0.6f;

        float Hardness()
        {
            var runtime = GameRuntime.Instance;
            var wood = runtime != null ? runtime.Content.Wood(WoodId) : null;
            return wood != null ? Mathf.Max(wood.Hardness, 0.2f) : 1f;
        }

        float Sharpness()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return 1f;

            // The chisel and what the person at the bank has on, which is hand work too.
            return runtime.Company.Power("lathe_speed", runtime.Content, Who(_user))
                   * Wearing.Factor(Core.Content.Workwear.Hand, _user);
        }

        void Finish()
        {
            var runtime = GameRuntime.Instance;
            Quality quality = Job.Result;
            bool broken = Job.Broken;
            bool clean = quality == Quality.Sanded;
            Vector3 where = _centre;
            int seat = Seat;
            var user = _user;
            Stop();
            NetGame.Touch();

            if (broken || quality == Quality.Scrap) Sounds.Play(Sounds.Snap, where, 0.9f);
            else Sounds.Play(Sounds.Tap, where, 0.9f, clean ? 1.5f : 1.1f);

            if (runtime == null) return;

            var recipe = runtime.Content.Recipe("lathe_dowel");
            if (recipe == null) return;

            var made = new ItemKey();
            for (int o = 0; o < recipe.Output.Count; o++)
            {
                var amount = recipe.Output[o];
                var item = runtime.Content.Item(amount.Item);
                var key = new ItemKey(amount.Item, item != null && item.HasWood ? WoodId : null);
                if (o == 0)
                {
                    key = key.With(quality);
                    made = key;
                }
                Hand(user, key, amount.Count);
            }

            // The price belongs in the message. Otherwise nobody notices that a lumpy dowel is
            // worth a third of a clean one.
            string worth = Pricing.ValueOf(made, runtime.Content).ToString();

            if (quality == Quality.Scrap)
            {
                Report(seat, broken
                    ? Lang.Pack("lathe.broken", worth)
                    : Lang.Pack("lathe.crooked", worth));
            }
            else
            {
                runtime.Company.Made(recipe, made, 1, true);
                Report(seat, quality == Quality.Sanded
                    ? Lang.Pack("lathe.clean", worth)
                    : Lang.Pack("lathe.done", worth));
            }
        }

        /// <summary>
        /// Into the hands of whoever turned it, and what does not fit onto the floor. The bench is already cleared by then, so the
        /// person is passed in and not looked up.
        /// </summary>
        void Hand(PlayerActor user, ItemKey key, int count)
        {
            int left = user != null && user.Carry != null ? user.Carry.Add(key, count) : count;
            for (int i = 0; i < left; i++)
                Grounds.Drop(key, 1, Drop() + Random.insideUnitSphere * 0.15f, Vector3.zero,
                             Random.insideUnitSphere);
        }

        void Stop()
        {
            ClearBlank();
            Job = null;
            Sleep();
            Seat = -1;
            _user = null;
            _mirror = false;

            // Only the view that was taken is given back. A guest at the bench never moved the
            // host's camera, so there is nothing to put right there.
            if (Active != this) return;

            ReturnCamera();
            Active = null;
            InputGate.Mode = InputGate.State.Play;
        }

        static void Say(string text)
        {
            Verdict = text;
            VerdictTime = Time.time;
            var runtime = GameRuntime.Instance;
            if (runtime != null) runtime.Note(Lang.T("note.lathe", text));
        }

        /// <summary>A verdict that came in over the wire, about our own piece.</summary>
        public static void Tell(string text) => Say(text);

        /// <summary>
        /// The bench went down with the world. Unity nulls the reference by itself, the flag
        /// and the verdict it does not.
        /// </summary>
        public static void Forget()
        {
            Active = null;
            _busy = 0;
            Verdict = null;
            VerdictTime = 0f;
        }

        void Wake()
        {
            if (_counted) return;
            _counted = true;
            _busy++;
        }

        void Sleep()
        {
            if (!_counted) return;
            _counted = false;
            _busy--;
            if (_busy < 0) _busy = 0;
        }

        void OnDestroy() => Sleep();
    }
}
