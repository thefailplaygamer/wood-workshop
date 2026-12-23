using System.Collections.Generic;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Net;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// One machine as you see it. The thing itself is a row in the factory list, this is only
    /// the body: it carries no state of its own and it has no Update, so a machine cannot drift
    /// apart from what the simulation says about it.
    /// </summary>
    public sealed class MachineThing : MonoBehaviour, IInteractable, INetThing, ILocalWindow
    {
        public Machine Data;
        public int Index;

        /// <summary>The name a guest uses for this machine. The place in the list is the name.</summary>
        public string NetId => "machine_" + Index;

        /// <summary>The machine whose boxes are open on this screen.</summary>
        public static MachineThing Open { get; private set; }
        public static string Notice { get; private set; }

        Renderer _lamp;
        Renderer _body;

        public MachineDef Def
        {
            get
            {
                var runtime = GameRuntime.Instance;
                return runtime != null && Data != null ? runtime.Content.Machine(Data.KindId) : null;
            }
        }

        public string Prompt(PlayerActor actor)
        {
            if (Data == null) return null;
            if (ReferenceEquals(Open, this)) return null;

            var def = Def;
            string name = def != null ? def.Display : Data.KindId;

            if (Machines.Held != null)
                return ReferenceEquals(Machines.Held, this) ? null : name;

            return Lang.T("prompt.machine", name, Says(Data, def));
        }

        /// <summary>What the machine would answer if you asked it why it stands still.</summary>
        public static string Says(Machine machine, MachineDef def)
        {
            if (machine == null) return "";

            switch (machine.Stop)
            {
                case MachineStop.Runs: return Lang.T("stop.runs", (int)(machine.Share * 100f));
                case MachineStop.NoInput: return Lang.T("stop.noinput");
                case MachineStop.OutputFull: return Lang.T("stop.outputfull");
                case MachineStop.NoHand: return Lang.T("stop.nohand");
                case MachineStop.NoPower: return Lang.T("stop.nopower");
                case MachineStop.Worn: return Lang.T("stop.worn");
                case MachineStop.Weather: return Lang.T("stop.weather");
                case MachineStop.Wrong: return Lang.T("stop.wrong");
                case MachineStop.Setup:
                    return Lang.T("stop.setup", (int)(machine.Setup / Core.Simulation.SimClock.TicksPerSecond) + 1);
                default: return Lang.T("stop.norecipe");
            }
        }

        public bool CanInteract(PlayerActor actor) => Open == null && Machines.Held == null;

        public void Interact(PlayerActor actor)
        {
            // Boxes are a window, and a window belongs to whoever pressed the key.
            if (actor != null && !actor.IsLocal) return;

            Open = this;
            Notice = null;
            InputGate.Mode = InputGate.State.Menu;
        }

        public void Close()
        {
            if (!ReferenceEquals(Open, this)) return;

            Open = null;
            Notice = null;
            InputGate.Mode = InputGate.State.Play;
        }

        public static void Say(string text) => Notice = text;

        public static void Forget()
        {
            Open = null;
            Notice = null;
        }

        /// <summary>
        /// The gate of a frame saw, for the two machines in the sawmill. Uprights at both ends
        /// of the table, a beam across the top, blades between them, and rollers in front of it
        /// and behind it, so it reads as something a log is pushed through.
        /// </summary>
        void Frame(float width, float depth)
        {
            float tall = 1.9f;
            float top = 0.92f + tall;

            foreach (float side in new[] { -1f, 1f })
                WorldBuilder.Box(transform, "Staender", new Vector3(side * (width / 2f - 0.3f), 0.92f + tall / 2f, 0f),
                                 new Vector3(0.22f, tall, 0.34f), Materials.Metal);

            WorldBuilder.Box(transform, "Joch", new Vector3(0f, top, 0f),
                             new Vector3(width - 0.3f, 0.22f, 0.4f), Materials.Metal);

            // The blades, a hand's width apart, which is what makes the squares.
            int blades = Mathf.Clamp(Mathf.RoundToInt(width), 3, 7);
            for (int i = 0; i < blades; i++)
            {
                float at = -width / 3f + width * 0.66f * i / (blades - 1);
                var sheet = WorldBuilder.Box(transform, "Blatt " + i, new Vector3(at, 0.92f + tall / 2f, 0f),
                                             new Vector3(0.03f, tall - 0.3f, 0.26f),
                                             Materials.Flat("blatt", new Color(0.78f, 0.78f, 0.8f)));
                Loose(sheet);
            }

            // Two rollers across the table, in front of the gate and behind it.
            foreach (float side in new[] { -1f, 1f })
            {
                var roller = WorldBuilder.Cylinder(transform, "Walze", new Vector3(0f, 1.02f, side * depth / 3.4f),
                                                   new Vector3(0.16f, width / 2.6f, 0.16f), Materials.DarkWood);
                roller.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                if (_turns == null) { _turns = roller.transform; _axis = Vector3.up; }
            }
        }

        /// <summary>Builds the body. Called once, by the manager, never by the machine itself.</summary>
        public void Dress(MachineDef def)
        {
            if (def == null) return;

            float width = def.FootprintX > 0f ? def.FootprintX : 1f;
            float depth = def.FootprintZ > 0f ? def.FootprintZ : 1f;

            // A machine stands on legs with a cabinet between them, and the body is what the
            // eye reads first, so it carries the colour when the machine is being carried.
            var housing = WorldBuilder.Box(transform, "Gehaeuse", new Vector3(0f, 0.52f, 0f),
                                          new Vector3(width * 0.86f, 0.62f, depth * 0.86f),
                                          Materials.Housing(def.Stage));
            _body = housing.GetComponent<Renderer>();
            _paint = Materials.Housing(def.Stage);

            for (int i = 0; i < 4; i++)
            {
                float lx = (i < 2 ? -1f : 1f) * (width / 2f - 0.07f);
                float lz = (i % 2 == 0 ? -1f : 1f) * (depth / 2f - 0.07f);

                WorldBuilder.Box(transform, "Bein " + i, new Vector3(lx, 0.22f, lz),
                                 new Vector3(0.08f, 0.44f, 0.08f), Materials.Metal);
            }

            WorldBuilder.Box(transform, "Tisch", new Vector3(0f, 0.88f, 0f),
                             new Vector3(width + 0.08f, 0.08f, depth + 0.08f), Materials.CastIron);

            // The motor hangs off the back, with a belt guard over it.
            WorldBuilder.Cylinder(transform, "Motor", new Vector3(-width / 2f + 0.1f, 0.58f, depth / 2f - 0.04f),
                                  new Vector3(0.2f, 0.12f, 0.2f), Materials.Metal)
                        .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            WorldBuilder.Box(transform, "Schalter", new Vector3(width / 2f - 0.06f, 0.72f, -depth / 2f + 0.14f),
                             new Vector3(0.1f, 0.14f, 0.16f), Materials.Flat("schalter", new Color(0.8f, 0.2f, 0.16f)));

            // One part on top says what kind of machine this is. A saw gets the blade across
            // the table, a turning or sanding machine a drum along it, and everything after
            // that a closed lid, because a wax bath with a saw blade in it is a lie.
            if (def.Stage <= 4 && width >= 2.5f)
            {
                // A saw this big is a gate: two uprights, a beam across them and a row of
                // blades hanging in it, with the log going through underneath. A single round
                // blade on a table of four by six metres would look like a toy.
                Frame(width, depth);
            }
            else if (def.Stage <= 4)
            {
                // Half in the table and half out of it, which is where a saw blade is.
                var blade = Meshes.Shape(transform, "Blatt", Meshes.Blade(), new Vector3(0f, 0.95f, 0f),
                                         new Vector3(0.52f, 0.008f, 0.52f),
                                         Materials.Flat("blatt", new Color(0.78f, 0.78f, 0.8f), 0.6f, 0.5f),
                                         Quaternion.Euler(0f, 0f, 90f));
                _turns = blade.transform;
                _axis = Vector3.up;

                Loose(WorldBuilder.Box(transform, "Spaltkeil", new Vector3(0f, 1.08f, 0.31f),
                                       new Vector3(0.012f, 0.34f, 0.06f), Materials.Metal));

                // The guard over the blade and the fence a board is pushed along.
                WorldBuilder.Box(transform, "Schutz", new Vector3(0f, 1.25f, 0.04f),
                                 new Vector3(0.05f, 0.05f, 0.58f), Materials.Flat("schutz", new Color(0.85f, 0.6f, 0.2f)));

                WorldBuilder.Box(transform, "Anschlag", new Vector3(0f, 1.0f, depth / 2f - 0.16f),
                                 new Vector3(width, 0.1f, 0.06f), Materials.Metal);
            }
            else if (def.Stage <= 7)
            {
                var drum = WorldBuilder.Cylinder(transform, "Walze", new Vector3(0f, 1.04f, 0f),
                                                 new Vector3(0.22f, width / 2.4f, 0.22f),
                                                 Materials.DarkWood);
                drum.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                _turns = drum.transform;
                _axis = Vector3.up;

                WorldBuilder.Box(transform, "Auflage", new Vector3(0f, 0.98f, -depth / 2f + 0.12f),
                                 new Vector3(width * 0.8f, 0.06f, 0.12f), Materials.Metal);
            }
            else if (def.Id == "carton_press")
            {
                // A press is a ram over a plate. What goes under it comes out as one piece,
                // and that is the whole machine in two parts.
                WorldBuilder.Box(transform, "Platte", new Vector3(0f, 0.96f, 0f),
                                 new Vector3(width * 0.6f, 0.06f, depth * 0.6f), Materials.Metal);

                for (int side = 0; side < 2; side++)
                    WorldBuilder.Box(transform, "Saeule " + side,
                                     new Vector3((side == 0 ? -1f : 1f) * width * 0.32f, 1.3f, 0f),
                                     new Vector3(0.1f, 0.74f, 0.1f), Materials.Metal);

                WorldBuilder.Box(transform, "Joch", new Vector3(0f, 1.66f, 0f),
                                 new Vector3(width * 0.74f, 0.12f, depth * 0.5f), Materials.Metal);

                var ram = WorldBuilder.Box(transform, "Stempel", new Vector3(0f, 1.42f, 0f),
                                           new Vector3(width * 0.5f, 0.3f, depth * 0.45f),
                                           Materials.Flat("stempel", new Color(0.72f, 0.3f, 0.2f)));
                _turns = ram.transform;
                _axis = Vector3.up;
            }
            else if (def.Id == "palletizer")
            {
                // An arm over a stack. The pallet lies on the floor beside it, because a
                // pallet never stood on a table in its life.
                WorldBuilder.Box(transform, "Saeule", new Vector3(-width * 0.34f, 1.4f, 0f),
                                 new Vector3(0.18f, 0.96f, 0.18f), Materials.Metal);

                var arm = WorldBuilder.Box(transform, "Arm", new Vector3(0f, 1.82f, 0f),
                                           new Vector3(width * 0.8f, 0.12f, 0.16f), Materials.Metal);
                _turns = arm.transform;
                _axis = Vector3.up;

                WorldBuilder.Box(transform, "Greifer", new Vector3(width * 0.22f, 1.6f, 0f),
                                 new Vector3(0.3f, 0.3f, depth * 0.4f),
                                 Materials.Flat("greifer", new Color(0.8f, 0.6f, 0.18f)));

                for (int board = -1; board <= 1; board++)
                    WorldBuilder.Box(transform, "Brett " + board,
                                     new Vector3(width * 0.2f + board * 0.26f, 0.96f, 0f),
                                     new Vector3(0.2f, 0.1f, depth * 0.6f), Materials.DarkWood);
            }
            else
            {
                WorldBuilder.Box(transform, "Deckel", new Vector3(0f, 1.0f, 0f),
                                 new Vector3(width * 0.7f, 0.16f, depth * 0.7f), Materials.Metal);

                var wheel = WorldBuilder.Cylinder(transform, "Handrad", new Vector3(width / 2f - 0.02f, 1.0f, 0f),
                                                  new Vector3(0.22f, 0.03f, 0.22f), Materials.Metal);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                _turns = wheel.transform;
                _axis = Vector3.up;
            }

            // Where the goods come out and where they go in. A belt snaps onto these two
            // marks, so on a machine nobody has used yet they have to be the first thing the
            // eye finds. Out at the front, in at the back, on every machine in the hall.
            float reach = depth / 2f + 0.25f;

            var chute = WorldBuilder.Box(transform, "Auswurf", new Vector3(0f, 0.8f, reach - 0.12f),
                                         new Vector3(width * 0.5f, 0.05f, 0.4f),
                                         Materials.Flat("auswurf", new Color(0.86f, 0.52f, 0.14f)));

            for (int side = 0; side < 2; side++)
            {
                var cheek = WorldBuilder.Box(chute.transform,
                                             "Wange " + side,
                                             new Vector3(side == 0 ? -0.52f : 0.52f, 1.4f, 0f),
                                             new Vector3(0.06f, 2.4f, 1f),
                                             Materials.Metal);

                Loose(cheek);
            }

            var tray = WorldBuilder.Box(transform, "Einwurf", new Vector3(0f, 0.82f, -reach + 0.12f),
                                        new Vector3(width * 0.5f, 0.05f, 0.4f),
                                        Materials.Flat("einwurf", new Color(0.44f, 0.5f, 0.58f)));

            var back = WorldBuilder.Box(tray.transform, "Blech", new Vector3(0f, 1.6f, -0.5f),
                                        new Vector3(1f, 3f, 0.14f), Materials.Metal);

            Loose(chute);
            Loose(tray);
            Loose(back);

            // The extraction hose, which is what tells a workshop from a garage.
            WorldBuilder.Cylinder(transform, "Absaugung", new Vector3(width / 2f - 0.1f, 0.5f, depth / 2f + 0.06f),
                                  new Vector3(0.14f, 0.26f, 0.14f), Materials.Flat("schlauch", new Color(0.3f, 0.3f, 0.32f)));

            var lamp = WorldBuilder.Box(transform, "Lampe", new Vector3(width / 2f - 0.12f, 1.0f, -depth / 2f),
                                        new Vector3(0.12f, 0.12f, 0.12f), Materials.Flat("lampe_aus", Color.gray));
            _lamp = lamp.GetComponent<Renderer>();

            // Nobody walks through a machine.
            var block = housing.GetComponent<Collider>();
            if (block != null) block.isTrigger = false;
        }

        /// <summary>
        /// Takes the hitbox off a part that is only there to be looked at. A chute at hip
        /// height that a player can walk into is a part that gets in the way.
        /// </summary>
        static void Loose(GameObject part)
        {
            if (part == null) return;

            var hit = part.GetComponent<Collider>();
            if (hit != null) Object.Destroy(hit);
        }

        /// <summary>The colour it was painted in, for when nobody is pushing it any more.</summary>
        Material _paint;

        Transform _turns;
        Vector3 _axis = Vector3.up;

        AudioSource _voice;
        float _loud;

        /// <summary>
        /// The machine's own sound, started once and then only turned up and down. Every kind
        /// has its own, so a running line is a line of different machines and not one noise.
        /// </summary>
        public void Hear(MachineDef def)
        {
            if (def == null || _voice != null) return;

            _voice = Sounds.Loop(Sounds.Work(def.Id, def.Stage), transform.position, transform);
            if (_voice != null) _voice.pitch = Sounds.Tone(def.Id, def.Stage);
        }

        /// <summary>
        /// Up while it works, down while it waits. A cut rather than a fade would click every
        /// time a machine changes its mind, and machines change their mind often.
        /// </summary>
        void Listen(float seconds)
        {
            if (_voice == null) return;

            bool runs = Data != null && Data.Stop == MachineStop.Runs;
            float want = runs ? 0.5f : 0f;

            _loud = Mathf.MoveTowards(_loud, want, seconds * (runs ? 2.2f : 1.2f));
            _voice.volume = _loud * Sounds.Volume * Sounds.ToolVolume;

            // A machine that is waiting is also standing still, so its pitch may drop with it.
            _voice.pitch = 0.82f + _loud * 0.36f;
        }

        /// <summary>
        /// Turns the blade, the drum or the wheel while the machine is running. Called by the
        /// manager, which already walks every machine once a frame, so nothing here keeps an
        /// Update of its own.
        /// </summary>
        public void Spin(float seconds)
        {
            Listen(seconds);

            if (_turns == null || Data == null) return;
            if (Data.Stop != MachineStop.Runs) return;

            _turns.Rotate(_axis, seconds * 900f, Space.Self);
        }

        /// <summary>
        /// The lamp on the housing. Green runs, yellow waits for a person, red is a problem.
        /// One glance across the hall should say which machine needs you.
        /// </summary>
        public void Light(bool hauling, bool fits)
        {
            if (_lamp == null) return;

            if (hauling)
            {
                _lamp.sharedMaterial = fits ? Green : Red;
                if (_body != null) _body.sharedMaterial = fits ? GreenBody : RedBody;
                return;
            }

            if (_body != null) _body.sharedMaterial = _paint;
            if (Data == null) return;

            switch (Data.Stop)
            {
                case MachineStop.Runs: _lamp.sharedMaterial = Green; break;
                case MachineStop.NoHand: _lamp.sharedMaterial = Yellow; break;
                case MachineStop.Setup: _lamp.sharedMaterial = Yellow; break;
                case MachineStop.NoInput: _lamp.sharedMaterial = Dark; break;
                case MachineStop.Weather: _lamp.sharedMaterial = Yellow; break;
                default: _lamp.sharedMaterial = Red; break;
            }
        }

        static Material Green => Materials.Flat("lampe_gruen", new Color(0.35f, 0.85f, 0.35f));
        static Material Yellow => Materials.Flat("lampe_gelb", new Color(0.9f, 0.78f, 0.3f));
        static Material Red => Materials.Flat("lampe_rot", new Color(0.85f, 0.3f, 0.25f));
        static Material Dark => Materials.Flat("lampe_aus", Color.gray);
        static Material GreenBody => Materials.Flat("rohbau_gruen", new Color(0.4f, 0.7f, 0.45f));
        static Material RedBody => Materials.Flat("rohbau_rot", new Color(0.7f, 0.42f, 0.4f));
    }

    /// <summary>
    /// The bridge between the factory list and the hall. One Update for all machines: it builds
    /// bodies for rows that have none, throws away bodies whose row is gone, tells the
    /// simulation who is standing next to what, and carries a machine when somebody pushes it.
    ///
    /// No machine has its own Update, which is the rule the whole production side rests on.
    /// </summary>
    public sealed class Machines : MonoBehaviour
    {
        /// <summary>Where a bought machine is put down, in the yard beside the door.</summary>
        public static readonly Vector2 Delivery = new Vector2(1.6f, -5.4f);

        /// <summary>How far from the middle of a machine somebody counts as standing at it.</summary>
        public const float Reach = 1.3f;

        /// <summary>The machine somebody is pushing around, if any.</summary>
        public static MachineThing Held { get; private set; }

        /// <summary>
        /// A machine that was just bought and belongs in somebody's hands as soon as it has a
        /// body. The body is built one frame later, which is why this waits here.
        /// </summary>
        public static Machine Awaited;

        static float _heldYaw;
        static float _oldX, _oldZ, _oldYaw;
        static int _oldLevel;
        static bool _fits;
        static string _notice;

        /// <summary>What the last attempt to put a machine down had to say.</summary>
        public static string Notice => _notice;

        /// <summary>
        /// What to do with the machine in your hands. Takes the place of the crosshair line
        /// while something is being pushed around.
        /// </summary>
        public static string Hint
        {
            get
            {
                if (Held == null) return null;
                if (_notice != null) return _notice;

                return _fits
                       ? Lang.T("haul.machine.put")
                       : Lang.T("haul.machine.no");
            }
        }

        public static bool Hauling => Held != null;

        readonly List<MachineThing> _bodies = new List<MachineThing>();
        Transform _yard;
        float _nextLook;
        PlayerActor[] _people = new PlayerActor[0];

        void Update()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return;

            Sync(runtime);

            if (!NetGame.IsGuest) Attend(runtime);

            Haul(runtime);
            Paint();

            // Anything that turns, turns here: one loop for all of them.
            int running = 0;

            for (int i = 0; i < _bodies.Count; i++)
            {
                var body = _bodies[i];
                if (body == null) continue;

                body.Spin(Time.deltaTime);
                if (body.Data != null && body.Data.Stop == MachineStop.Runs) running++;
            }

            if (Haze.Instance != null) Haze.Instance.Busy(running);
        }

        // ---- bodies ---------------------------------------------------------------------

        void Sync(GameRuntime runtime)
        {
            var factory = runtime.Company.Factory;

            // Rows that lost their body, and bodies whose row is gone.
            for (int i = _bodies.Count - 1; i >= 0; i--)
            {
                var body = _bodies[i];
                if (body == null) { _bodies.RemoveAt(i); continue; }

                bool still = false;
                for (int m = 0; m < factory.Count; m++)
                    if (ReferenceEquals(factory.At(m), body.Data)) { still = true; body.Index = m; break; }

                if (still) continue;

                if (ReferenceEquals(Held, body)) Held = null;
                body.Close();
                Object.Destroy(body.gameObject);
                _bodies.RemoveAt(i);
            }

            for (int m = 0; m < factory.Count; m++)
            {
                var data = factory.At(m);
                if (Body(data) != null) continue;

                var def = runtime.Content.Machine(data.KindId);
                if (def == null) continue;

                if (_yard == null)
                {
                    _yard = new GameObject("Machines").transform;
                    _yard.SetParent(Bootstrap.WorldRoot, false);
                }

                var go = new GameObject(def.Name);
                go.transform.SetParent(_yard, false);

                var thing = go.AddComponent<MachineThing>();
                thing.Data = data;
                thing.Index = m;
                thing.Dress(def);
                thing.Hear(def);

                _bodies.Add(thing);

                // Bought from the build menu: it goes straight into the hands of whoever
                // bought it, instead of standing in the yard waiting to be fetched.
                if (Awaited != null && ReferenceEquals(data, Awaited))
                {
                    Awaited = null;
                    Grab(thing);
                }
            }

            if (Awaited != null && Body(Awaited) != null) Awaited = null;

            // Everything stands where the data says it stands, every frame, so a machine that
            // moved on the host is in the right place here too.
            for (int i = 0; i < _bodies.Count; i++)
            {
                var body = _bodies[i];
                if (body == null || body.Data == null) continue;
                if (ReferenceEquals(Held, body)) continue;

                body.transform.localPosition = new Vector3(body.Data.X,
                    WorldBuilder.LevelHeight(body.Data.Level), body.Data.Z);
                body.transform.localRotation = Quaternion.Euler(0f, body.Data.Yaw, 0f);
            }
        }

        MachineThing Body(Machine data)
        {
            for (int i = 0; i < _bodies.Count; i++)
                if (_bodies[i] != null && ReferenceEquals(_bodies[i].Data, data)) return _bodies[i];

            return null;
        }

        void Paint()
        {
            for (int i = 0; i < _bodies.Count; i++)
            {
                var body = _bodies[i];
                if (body == null) continue;
                body.Light(ReferenceEquals(Held, body), _fits);
            }
        }

        // ---- who is standing where ------------------------------------------------------

        /// <summary>
        /// A half automatic machine runs while somebody is next to it. Who that is does not
        /// matter, host or guest, so this looks at every person in the hall.
        /// </summary>
        void Attend(GameRuntime runtime)
        {
            if (Time.time >= _nextLook)
            {
                _nextLook = Time.time + 0.25f;
                _people = Object.FindObjectsByType<PlayerActor>(FindObjectsSortMode.None);
            }

            var factory = runtime.Company.Factory;

            for (int m = 0; m < factory.Count; m++)
            {
                var data = factory.At(m);
                var def = runtime.Content.Machine(data.KindId);

                float width, depth;
                if (def != null) Factory.Footprint(def, data.Yaw, out width, out depth);
                else { width = 1f; depth = 1f; }

                float near = Reach + (width > depth ? width : depth) / 2f;
                data.Attended = Somebody(data.X, data.Z, near, data.Level);
            }
        }

        bool Somebody(float x, float z, float near, int level = 0)
        {
            float limit = near * near;
            float floor = WorldBuilder.LevelHeight(level);

            for (int i = 0; i < _people.Length; i++)
            {
                var person = _people[i];
                if (person == null) continue;

                var at = person.transform.position;
                float dx = at.x - x;
                float dz = at.z - z;

                // Standing under the deck is not standing at a machine on top of it.
                if (at.y < floor - 1.2f || at.y > floor + 1.8f) continue;

                if (dx * dx + dz * dz <= limit) return true;
            }

            return false;
        }

        // ---- pushing a machine ----------------------------------------------------------

        void Haul(GameRuntime runtime)
        {
            var player = Bootstrap.Player;
            if (player == null) return;

            if (Held == null)
            {
                if (InputGate.Blocked) return;

                var target = Interactor.Target as MachineThing;
                if (target != null && Input.GetKeyDown(Keys.Haul)) Grab(target);
                return;
            }

            // While a machine is in your hands it hangs in front of you and the keys belong to
            // it. Escape and a closing window let go of it, nothing is left stuck in the air.
            if (InputGate.Mode == InputGate.State.Menu) { Give(runtime); return; }

            if (Input.GetKeyDown(Keys.Turn)) _heldYaw = Factory.Quarter(_heldYaw + 90f);

            var head = player.Head != null ? player.Head : player.transform;
            var ahead = head.forward;
            ahead.y = 0f;
            if (ahead.sqrMagnitude < 0.001f) ahead = Vector3.forward;
            ahead.Normalize();

            // Far enough ahead that it never comes down on the person pushing it. The frame saw
            // is six metres long, and an arm's length was the middle of it.
            float wide, deep;
            Factory.Footprint(Held.Def, _heldYaw, out wide, out deep);
            float arm = Mathf.Abs(ahead.x) * wide / 2f + Mathf.Abs(ahead.z) * deep / 2f + 0.6f;

            var spot = player.transform.position + ahead * Mathf.Max(1.7f, arm);

            // Which floor it would land on is which floor the person is standing on.
            int level = player.transform.position.y > WorldBuilder.DeckTop - 1f
                        ? Core.Simulation.Walk.Deck : Core.Simulation.Walk.Ground;

            Held.transform.localPosition =
                new Vector3(spot.x, WorldBuilder.LevelHeight(level), spot.z);
            Held.transform.localRotation = Quaternion.Euler(0f, _heldYaw, 0f);

            _fits = Fits(runtime, Held.Data, spot.x, spot.z, _heldYaw, level)
                    && !OnSomebody(spot, wide, deep);

            if (Input.GetKeyDown(Keys.Use) || Input.GetKeyDown(Keys.Haul))
                Put(runtime, spot.x, spot.z, level);
            else if (Input.GetKeyDown(Keys.Cancel)) Give(runtime);
        }

        /// <summary>Whether somebody else is standing where it would come down.</summary>
        static bool OnSomebody(Vector3 spot, float width, float depth)
        {
            foreach (var other in FindObjectsByType<RemoteAvatar>(FindObjectsSortMode.None))
            {
                var at = other.transform.position;

                if (Mathf.Abs(at.x - spot.x) < width / 2f + 0.3f &&
                    Mathf.Abs(at.z - spot.z) < depth / 2f + 0.3f &&
                    Mathf.Abs(at.y - spot.y) < 1.5f) return true;
            }

            return false;
        }

        void Grab(MachineThing target)
        {
            if (target == null || target.Data == null) return;

            if (NetGame.Pushed(target.Data))
            {
                Remark.Say(Lang.T("haul.taken"));
                return;
            }

            Held = target;
            _heldYaw = target.Data.Yaw;
            _oldX = target.Data.X;
            _oldZ = target.Data.Z;
            _oldLevel = target.Data.Level;
            _oldYaw = target.Data.Yaw;
            _notice = null;

            if (NetGame.IsGuest) NetGame.Ask(IntentKind.Haul, target.NetId);
        }

        void Put(GameRuntime runtime, float x, float z, int level)
        {
            if (Held == null) return;

            if (!_fits)
            {
                _notice = Lang.T("haul.machine.notice");
                return;
            }

            if (NetGame.IsGuest)
            {
                // The host decides. The wish carries the spot in centimetres and the quarter
                // turn, because a guest may not write into the workshop.
                NetGame.Ask(IntentKind.Settle, Held.NetId, Centimetres(x, z),
                            (int)(_heldYaw / 90f) | (level << 8));
            }
            else
            {
                Held.Data.X = x;
                Held.Data.Z = z;
                Held.Data.Level = level;
                Held.Data.Yaw = Factory.Quarter(_heldYaw);

                // The floor is not what it was, so anybody walking it needs a new map.
                if (GameRuntime.Instance != null && GameRuntime.Instance.Company != null)
                    GameRuntime.Instance.Company.Factory.Moved();
            }

            _notice = null;
            Held = null;
        }

        /// <summary>Back where it came from, nothing moved.</summary>
        void Give(GameRuntime runtime)
        {
            if (Held == null) return;

            if (NetGame.IsGuest) NetGame.Ask(IntentKind.Settle, Held.NetId, Centimetres(_oldX, _oldZ),
                                             (int)(_oldYaw / 90f) | (_oldLevel << 8));

            Held.Data.Level = _oldLevel;
            Held.transform.localPosition =
                new Vector3(_oldX, WorldBuilder.LevelHeight(_oldLevel), _oldZ);
            Held.transform.localRotation = Quaternion.Euler(0f, _oldYaw, 0f);
            Held = null;
            _notice = null;
        }

        /// <summary>
        /// Two numbers in one, in centimetres: the yard is forty metres across, so both fit in
        /// sixteen bits each with room left over.
        /// </summary>
        public static int Centimetres(float x, float z) =>
            ((Mathf.RoundToInt(x * 100f) + 8000) << 16) | (Mathf.RoundToInt(z * 100f) + 8000);

        public static void Metres(int packed, out float x, out float z)
        {
            x = (((packed >> 16) & 0xFFFF) - 8000) / 100f;
            z = ((packed & 0xFFFF) - 8000) / 100f;
        }

        /// <summary>
        /// Whether a machine may stand there: inside the hall or in the yard, and nothing else
        /// in the way. The hall is checked here and not in the core, because where the walls
        /// are is a question about this world and not about the rules of production.
        /// </summary>
        public static bool Fits(GameRuntime runtime, Machine machine, float x, float z, float yaw,
                                int level = 0)
        {
            if (runtime == null || machine == null) return false;

            var def = runtime.Content.Machine(machine.KindId);
            if (def == null) return false;

            float width, depth;
            Factory.Footprint(def, yaw, out width, out depth);

            if (!Inside(x, z, width, depth, level)) return false;

            return runtime.Company.Factory.Free(runtime.Content, machine.KindId, x, z, yaw, level,
                                               machine);
        }

        /// <summary>
        /// Whether a machine of this size may stand here. The firm owns pieces of floor, the
        /// garage and the yard from the first day and the rest once they are bought, and a
        /// machine has to fit on one of them whole. Standing half in a wall was never the
        /// wall's fault.
        /// </summary>
        public static bool Inside(float x, float z, float width, float depth, int level = 0)
        {
            var runtime = GameRuntime.Instance;
            var company = runtime != null ? runtime.Company : null;

            // Upstairs there is one piece of floor and a hole in it, and nothing else counts.
            if (level == Core.Simulation.Walk.Deck)
            {
                if (company == null || !company.Deckbuilt) return false;

                var deck = WorldBuilder.DeckArea;
                var well = WorldBuilder.WellArea;

                if (!Within(x, z, width, depth, deck.x, deck.y, deck.z, deck.w)) return false;

                bool overTheWell = Away(x, well.x) < (width + well.z) / 2f
                                && Away(z, well.y) < (depth + well.w) / 2f;

                return !overTheWell;
            }

            var places = WorldBuilder.Places;

            for (int i = 0; i < places.Length; i++)
            {
                var place = places[i];

                if (!string.IsNullOrEmpty(place.Needs) &&
                    (company == null || !company.IsUnlocked(place.Needs))) continue;

                if (!string.IsNullOrEmpty(place.Also) &&
                    (company == null || !company.IsUnlocked(place.Also))) continue;

                var area = place.Area;
                if (Within(x, z, width, depth, area.x, area.y, area.z, area.w)) return true;
            }

            return false;
        }

        static float Away(float a, float b) => a > b ? a - b : b - a;

        static bool Within(float x, float z, float width, float depth,
                           float areaX, float areaZ, float areaWidth, float areaDepth)
        {
            return x - width / 2f >= areaX - areaWidth / 2f
                && x + width / 2f <= areaX + areaWidth / 2f
                && z - depth / 2f >= areaZ - areaDepth / 2f
                && z + depth / 2f <= areaZ + areaDepth / 2f;
        }

        /// <summary>
        /// Lets go of everything. Called when the world is rebuilt, so no machine body outlives
        /// the hall it stood in.
        /// </summary>
        public static void Clear()
        {
            Held = null;
            _notice = null;
            MachineThing.Forget();
        }
    }
}
