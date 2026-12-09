using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Minigames;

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
        public string NetId => "lathe";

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
            if (Holding(actor)) return "[E] drechseln";
            return "Drechselbank, braucht einen Rohling";
        }

        public bool CanInteract(PlayerActor actor) => Active == null && Holding(actor);

        public void Interact(PlayerActor actor) => Begin(actor);

        static bool Holding(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (actor == null || runtime == null) return false;

            var pack = actor.Pack ?? runtime.Company.Pack;
            return pack != null && pack.HasSelection && pack.SelectedKey.ItemId == "blank";
        }

        PlayerActor _user;

        public void Begin(PlayerActor actor)
        {
            if (!Holding(actor)) return;

            // The lathe is a window with a mouse in it. Until a guest can drive one, it stays
            // with whoever is sitting here.
            if (actor != null && !actor.IsLocal)
            {
                GameRuntime.Instance.Note("[Netz] Die Drechselbank geht im Netz noch nicht");
                return;
            }

            _user = actor;
            WoodId = GameRuntime.Instance.Company.Pack.SelectedKey.WoodId;
            actor.Carry.Consume();

            // A steady hand widens the band that counts as finished.
            float band = 0.07f * GameRuntime.Instance.Company.Multiplier("lathe_band", GameRuntime.Instance.Content);
            Job = new LatheJob(24, 1f, 0.45f, band);
            Since = Time.time;
            Cursor = 0.5f;
            Active = this;
            InputGate.Mode = InputGate.State.Minigame;

            BuildBlank();
            TakeCamera();

            _chips = Chips.Build(transform.parent, _centre, WoodId);
            _hiss = Sounds.Loop(Sounds.Chisel, _centre, transform.parent);
            Sounds.Play(Sounds.Spin, _centre);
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
            _hiss.volume = Mathf.Lerp(_hiss.volume, want * Sounds.Volume, 14f * Time.deltaTime);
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

        void Update()
        {
            if (Active != this || Job == null) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Stop();
                Hand(new ItemKey("blank", WoodId), 1);
                Say("Abgebrochen");
                return;
            }

            float sideways = Input.GetAxisRaw("Mouse X");
            float travel = Mathf.Abs(sideways);
            Cursor = Mathf.Clamp(Cursor + sideways * CursorSpeed, -Job.Overrun, 1f + Job.Overrun);

            // Wheel forward sets the chisel one stage deeper, wheel back lifts it. The depth
            // line is what makes a straight dowel possible: it never cuts below itself, so the
            // wood ends up as even as the line was steady.
            float wheel = Input.GetAxisRaw("Mouse ScrollWheel");
            if (Mathf.Abs(wheel) > 0.0001f) Job.SetDepth(Job.Depth - Mathf.Sign(wheel) * DepthStep);

            if (travel > 0.0001f)
                Job.Cut(Cursor, travel * Removal * Sharpness() / Hardness());

            Spray(Job.LastTaken);
            Hiss(Job.LastTaken, travel);
            ShowBlank();

            if (Job.Broken || Job.Done) Finish();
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
            return runtime != null ? runtime.Company.Power("lathe_speed", runtime.Content) : 1f;
        }

        void Finish()
        {
            var runtime = GameRuntime.Instance;
            Quality quality = Job.Result;
            bool broken = Job.Broken;
            bool clean = quality == Quality.Sanded;
            Vector3 where = _centre;
            Stop();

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
                Hand(key, amount.Count);
            }

            // The price belongs in the message. Otherwise nobody notices that a lumpy dowel is
            // worth a third of a clean one.
            string worth = Pricing.ValueOf(made, runtime.Content).ToString();

            if (quality == Quality.Scrap)
            {
                Say(broken ? "Gebrochen, Ausschuss für " + worth : "Krumm geworden, Ausschuss für " + worth);
            }
            else
            {
                runtime.Company.DowelsMade++;
                Say(quality == Quality.Sanded
                    ? "Sauber, kein Schleifen nötig, " + worth
                    : "Dübel fertig, " + worth);
            }
        }

        /// <summary>Into the pack, and whatever does not fit onto the floor beside the lathe.</summary>
        void Hand(ItemKey key, int count)
        {
            int left = _user != null ? _user.Carry.Add(key, count) : count;
            for (int i = 0; i < left; i++)
                ItemFactory.SpawnOnGround(key, Drop() + Random.insideUnitSphere * 0.15f, transform.parent)
                           .MakePhysical(Vector3.zero, Random.insideUnitSphere);
        }

        void Stop()
        {
            ClearBlank();
            ReturnCamera();
            Job = null;
            Active = null;
            InputGate.Mode = InputGate.State.Play;
        }

        static void Say(string text)
        {
            Verdict = text;
            VerdictTime = Time.time;
            var runtime = GameRuntime.Instance;
            if (runtime != null) runtime.Note("[Drechselbank] " + text);
        }
    }
}
