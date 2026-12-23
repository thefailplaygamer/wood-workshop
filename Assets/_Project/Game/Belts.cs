using System.Collections.Generic;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Net;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// One section of transport as you see it. The section itself is a row in a list; this is
    /// the frame, the rollers and the parcels lying on it. No Update of its own.
    ///
    /// One press lays on what you carry or takes the front parcel off. At a crank belt it also
    /// starts the handle, which turns until the key is pressed again with empty hands. That is
    /// what makes one person crank while the other lays on.
    /// </summary>
    public sealed class BeltThing : MonoBehaviour, IHoldInteractable, INetThing
    {
        public Belt Data;
        public int Index;

        public string NetId => "belt_" + Index;

        readonly List<Transform> _parcels = new List<Transform>();

        /// <summary>What is riding in each parcel, so a shape is built only when it changes.</summary>
        readonly List<ItemKey> _carried = new List<ItemKey>();
        Renderer _frame;

        public BeltDef Def
        {
            get
            {
                var runtime = GameRuntime.Instance;
                return runtime != null && Data != null ? runtime.Content.Belt(Data.KindId) : null;
            }
        }

        public float Progress => 0f;

        public string Prompt(PlayerActor actor)
        {
            if (Data == null) return null;
            if (Belts.Held != null) return null;

            var def = Def;
            string name = def != null ? def.Display : Data.KindId;

            if (def != null && def.Junction == Junction.Sort)
                return Lang.T("prompt.sorter", name, Filter(Data, GameRuntime.Instance),
                              Says(Data));

            string what = actor != null && actor.Carry != null && actor.Carry.IsCarrying
                          ? "belt.put"
                          : Data.Load.Count > 0 ? "belt.take" : null;

            if (def != null && def.NeedsCrank) what = "belt.crank";

            string line = what == null
                ? Lang.T("prompt.belt.bare", name, Says(Data))
                : Lang.T("prompt.belt", name, Lang.T(what), Says(Data));

            // The wrench does one of two things, so the hint says which one.
            string wrench = !Tapped ? "prompt.belt.wrench"
                          : Data.Tap ? "prompt.belt.untap" : "prompt.belt.tap";

            return line + "   " + Lang.T(wrench);
        }

        /// <summary>Whether this section starts at something it could help itself from.</summary>
        bool Tapped
        {
            get
            {
                var def = Def;
                if (def == null || Belts.Ends == null) return false;

                float x, z;
                Data.Start(def, out x, out z);
                return Belts.Ends.Giving(x, z, Data.Height) != null;
            }
        }

        /// <summary>What a sorter is set to, in words.</summary>
        public static string Filter(Belt belt, GameRuntime runtime)
        {
            if (belt == null || string.IsNullOrEmpty(belt.Wanted))
                return Lang.T("belt.sorter.open");

            var item = runtime != null ? runtime.Content.Item(belt.Wanted) : null;

            return Lang.T("belt.sorter.set", item != null ? item.Display : belt.Wanted);
        }

        public static string Says(Belt belt)
        {
            if (belt == null) return "";

            switch (belt.Stop)
            {
                case BeltStop.Runs: return Lang.T("belt.runs");
                case BeltStop.Empty: return Lang.T("belt.empty");
                case BeltStop.Blocked: return Lang.T("belt.blocked");
                case BeltStop.NoCrank: return Lang.T("belt.nocrank");
                case BeltStop.NoSlope: return Lang.T("belt.noslope");
                case BeltStop.NoPower: return Lang.T("stop.nopower");
                default: return Lang.T("belt.unknown");
            }
        }

        public bool CanInteract(PlayerActor actor) => Belts.Held == null;

        public void Interact(PlayerActor actor) => Hands(actor);

        /// <summary>A guest's hands are the host's doing, and the host hears of the start itself.</summary>
        public void BeginHold(PlayerActor actor)
        {
            if (!NetGame.IsGuest || !actor.IsLocal) Hands(actor);
        }

        public bool Lasts(PlayerActor actor)
        {
            var def = Def;
            return def != null && def.NeedsCrank && Data != null && Belts.Held == null;
        }

        public void Hold(PlayerActor actor, float deltaTime)
        {
            var def = Def;
            if (def == null || !def.NeedsCrank || Data == null) return;

            // The crank only counts while somebody really holds it, so the manager clears it
            // again at the end of every frame.
            Belts.Crank(Data);
        }

        public void EndHold(PlayerActor actor)
        {
            if (Data != null) Data.Cranked = false;
        }

        /// <summary>
        /// What one press does: lay on what you carry, or take the front parcel. The hand in
        /// question can belong to a guest, so everything goes through the actor.
        /// </summary>
        void Hands(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || Data == null || actor == null) return;

            // A guest asks, the host does it, the answer comes with the next picture.
            if (NetGame.IsGuest && actor.IsLocal)
            {
                NetGame.Ask(IntentKind.Use, NetId);
                return;
            }

            var def = Def;
            if (def != null && def.Junction == Junction.Sort)
            {
                Data.Wanted = Belts.Next(runtime, Data.Wanted);
                return;
            }

            var carry = actor.Carry;
            var belts = runtime.Company.Conveyors;
            var pack = actor.Pack;

            if (carry != null && carry.IsCarrying && pack != null)
            {
                var key = pack.SelectedKey;
                if (!key.IsEmpty && belts.PutOn(runtime.Content, Data, key, 1) == 0) carry.Consume();
                return;
            }

            ItemKey taken;
            int count;
            if (!belts.TakeOff(Data, out taken, out count)) return;

            // Into the pack, and what does not fit lies back on the section.
            int left = runtime.Company.PickUp(Crew(runtime, actor), taken, count);
            if (left > 0) belts.PutOn(runtime.Content, Data, taken, left);
        }

        static CrewMember Crew(GameRuntime runtime, PlayerActor actor)
        {
            var pack = actor.Pack;
            if (pack == null) return null;

            foreach (var member in runtime.Company.Crew.Members)
                if (ReferenceEquals(member.Pack, pack)) return member;

            return null;
        }

        /// <summary>Builds the frame. Called once, by the manager.</summary>
        readonly List<Transform> _rollers = new List<Transform>();
        Renderer _band;
        float _rolled;

        /// <summary>
        /// Turns the rollers and pulls the belt along while something is on its way. Called by
        /// the manager, which walks every belt once a frame anyway.
        /// </summary>
        public void Run(float seconds, bool moving)
        {
            if (!moving) return;

            _rolled += seconds * 0.9f;

            for (int i = 0; i < _rollers.Count; i++)
                if (_rollers[i] != null) _rollers[i].Rotate(Vector3.up, seconds * 520f, Space.Self);

            if (_band == null) return;

            // The belt itself is a texture that keeps sliding backwards under the goods.
            var block = new MaterialPropertyBlock();
            _band.GetPropertyBlock(block);

            block.SetVector("_BaseMap_ST", new Vector4(1f, 6f, 0f, -_rolled));
            block.SetVector("_MainTex_ST", new Vector4(1f, 6f, 0f, -_rolled));

            _band.SetPropertyBlock(block);
        }

        public void Dress(BeltDef def)
        {
            if (def == null) return;

            float length = def.Length;
            float width = def.Width;

            if (def.Lifts) { Shaft(def); return; }

            // A flat deck the full width of the section, the way a parcel belt on a factory
            // floor is built. No side rails: things are set on it and taken off it from any
            // side, and a rail only hid what was travelling.
            var frame = WorldBuilder.Box(transform, "Rahmen", new Vector3(0f, -0.05f, 0f),
                                         new Vector3(width, 0.08f, length), Materials.BeltFrame);
            _frame = frame.GetComponent<Renderer>();

            // A roller is a bar across the belt, as long as the belt is wide and as thick as
            // a thumb. It was built the other way round for a while, which is why the line
            // looked like a row of tyres.
            int rollers = def.Slots;
            for (int i = 0; i < rollers; i++)
            {
                float along = length * (i + 0.5f) / rollers - length / 2f;
                var roller = WorldBuilder.Cylinder(transform, "Rolle", new Vector3(0f, 0.01f, along),
                                                   new Vector3(0.05f, width / 2f - 0.01f, 0.05f),
                                                   Materials.Metal);
                roller.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                _rollers.Add(roller.transform);

                var collider = roller.GetComponent<Collider>();
                if (collider != null) Object.Destroy(collider);
            }

            // The belt over the rollers. It is what you see moving, so it is also what tells
            // you at a glance whether the line is running.
            var band = WorldBuilder.Box(transform, "Band", new Vector3(0f, 0.025f, 0f),
                                        new Vector3(width - 0.01f, 0.012f, length - 0.01f),
                                        Materials.Rubber);

            Object.Destroy(band.GetComponent<Collider>());
            _band = band.GetComponent<Renderer>();

            // A painted edge along both sides. Low enough that nothing is hidden and nothing
            // is in the way of a hand, high enough that a line of sections reads as one line
            // across the hall instead of as a row of tables.
            for (int side = 0; side < 2; side++)
            {
                var edge = WorldBuilder.Box(transform, "Kante " + side,
                                            new Vector3((side == 0 ? -1f : 1f) * (width / 2f - 0.018f),
                                                        0.02f, 0f),
                                            new Vector3(0.036f, 0.07f, length),
                                            Materials.Flat("bandkante", new Color(0.82f, 0.66f, 0.18f)));

                var hit = edge.GetComponent<Collider>();
                if (hit != null) Object.Destroy(hit);
            }

            Legs(def);
            _dressed = def;

            // A junction gets a post on top, so you can tell the three of them apart from the
            // other side of the hall.
            if (def.Junction != Junction.None)
            {
                var post = WorldBuilder.Box(transform, "Post", new Vector3(0f, 0.22f, 0f),
                                            new Vector3(0.1f, 0.44f, 0.1f), Materials.Metal);

                var head = WorldBuilder.Box(post.transform, "Head", new Vector3(0f, 0.3f, 0f),
                                            new Vector3(1.6f, 0.4f, 1.6f), Mark(def.Junction));

                var hit = head.GetComponent<Collider>();
                if (hit != null) Object.Destroy(hit);

                hit = post.GetComponent<Collider>();
                if (hit != null) Object.Destroy(hit);
            }

            // A handle, so you can see which end is the crank end.
            if (def.NeedsCrank)
                WorldBuilder.Cylinder(transform, "Kurbel", new Vector3(width / 2f + 0.08f, -0.2f, -length / 2f + 0.2f),
                                      new Vector3(0.06f, 0.14f, 0.06f), Materials.DarkWood)
                            .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        /// <summary>
        /// A lift: a square base, two masts up to the floor above and a platform that rides
        /// between them. No rollers and no band, because nothing travels along it.
        /// </summary>
        void Shaft(BeltDef def)
        {
            float width = def.Width;
            float climb = WorldBuilder.DeckTop;

            WorldBuilder.Box(transform, "Fuss", new Vector3(0f, -0.06f, 0f),
                             new Vector3(width, 0.12f, width), Materials.BeltFrame);

            foreach (var side in new[] { -1f, 1f })
            {
                var mast = WorldBuilder.Box(transform, "Mast " + side,
                                            new Vector3(side * (width / 2f - 0.05f), climb / 2f, 0f),
                                            new Vector3(0.08f, climb, 0.08f), Materials.Metal);

                Object.Destroy(mast.GetComponent<Collider>());
            }

            // The head at the top, where the chain goes over, and a plate for the parcel to
            // stand on. Both are what makes it read as a hoist from across the hall.
            var head = WorldBuilder.Box(transform, "Kopf", new Vector3(0f, climb + 0.08f, 0f),
                                        new Vector3(width, 0.12f, width * 0.5f), Materials.Metal);
            Object.Destroy(head.GetComponent<Collider>());

            var plate = WorldBuilder.Box(transform, "Korb", new Vector3(0f, 0.1f, 0f),
                                         new Vector3(width - 0.14f, 0.06f, width - 0.14f),
                                         Materials.BeltFrame);
            Object.Destroy(plate.GetComponent<Collider>());

            _plate = plate.transform;

            Legs(def);
            _dressed = def;
        }

        /// <summary>The basket of a lift, which rides up with whatever is in it.</summary>
        Transform _plate;

        /// <summary>
        /// What holds the section up. On the floor that is two short feet; built high it is a
        /// pair of posts per end down to the ground with a brace across them, because a belt
        /// hanging in the air at chest height looked like a mistake.
        /// </summary>
        BeltDef _dressed;
        float _standsAt = float.NaN;

        /// <summary>
        /// Builds the supports again when somebody has moved the section up or down. The height
        /// is changed while carrying it, long after it was dressed.
        /// </summary>
        public void Carry()
        {
            if (_dressed == null || Data == null) return;
            if (!float.IsNaN(_standsAt) && Mathf.Abs(_standsAt - Data.Height) < 0.02f) return;

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child.name.StartsWith("Bein") || child.name.StartsWith("Stuetze") ||
                    child.name.StartsWith("Riegel"))
                    Object.Destroy(child.gameObject);
            }

            Legs(_dressed);
        }

        void Legs(BeltDef def)
        {
            float length = def.Length;
            float width = def.Width;
            float up = Data != null ? Data.Height : 0f;

            _standsAt = up;

            // How far down to its own floor. The belt's own body already sits at that height,
            // and on the mezzanine the floor is not nought.
            float drop = up + 0.78f -
                         (Data != null ? WorldBuilder.LevelHeight(Data.Level) : 0f);

            foreach (var end in new[] { -1f, 1f })
            {
                float along = end * (length / 2f - 0.12f);

                if (drop < 1.1f)
                {
                    // Low enough for one foot in the middle.
                    var foot = WorldBuilder.Box(transform, "Bein " + end,
                                                new Vector3(0f, -drop / 2f - 0.09f, along),
                                                new Vector3(0.08f, drop, 0.08f), Materials.BeltFrame);

                    Object.Destroy(foot.GetComponent<Collider>());
                    continue;
                }

                // High up: a post either side, so it reads as a trestle and not as a pole.
                foreach (var side in new[] { -1f, 1f })
                {
                    var post = WorldBuilder.Box(transform, "Stuetze " + end + " " + side,
                                                new Vector3(side * (width / 2f - 0.06f),
                                                            -drop / 2f - 0.09f, along),
                                                new Vector3(0.07f, drop, 0.07f), Materials.BeltFrame);

                    Object.Destroy(post.GetComponent<Collider>());
                }

                var brace = WorldBuilder.Box(transform, "Riegel " + end,
                                             new Vector3(0f, -drop * 0.75f - 0.09f, along),
                                             new Vector3(width - 0.1f, 0.05f, 0.05f),
                                             Materials.BeltFrame);

                Object.Destroy(brace.GetComponent<Collider>());
            }
        }

        /// <summary>
        /// A wrench to this section. Where it starts at a box, a stand or a landing, that
        /// switches the tap on and off. Everywhere else it turns the section round, so what it
        /// used to take out of a machine it now feeds in.
        /// </summary>
        public void Wrench(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || Data == null) return;

            if (NetGame.IsGuest && actor != null && actor.IsLocal)
            {
                NetGame.Ask(IntentKind.Wrench, NetId);
                return;
            }

            if (Def == null) return;

            if (Tapped)
            {
                Data.Tap = !Data.Tap;
                Belts.Say(Lang.T(Data.Tap ? "belt.tap.on" : "belt.tap.off"));
                Sounds.Play(Sounds.Clunk, transform.position, 0.6f);
                return;
            }

            Data.Yaw = Factory.Quarter(Data.Yaw + 180f);
            Belts.Say(Lang.T("belt.turned"));
            Sounds.Play(Sounds.Clunk, transform.position, 0.6f);
        }

        /// <summary>
        /// Lays the goods out along the section. What rides past is the thing itself, a log
        /// lying across the belt and a dowel the size of a dowel, because a line of grey
        /// blocks told nobody what the works were making. Built and taken apart by the
        /// manager: a parcel is not an object anybody can pick up.
        /// </summary>
        public void Show(BeltDef def, GameRuntime runtime)
        {
            if (def == null || Data == null) return;

            while (_parcels.Count < Data.Load.Count)
            {
                var holder = new GameObject("Paket");
                holder.transform.SetParent(transform, false);

                _parcels.Add(holder.transform);
                _carried.Add(ItemKey.None);
            }

            for (int i = 0; i < _parcels.Count; i++)
            {
                var parcel = _parcels[i];
                if (parcel == null) continue;

                if (i >= Data.Load.Count)
                {
                    parcel.gameObject.SetActive(false);
                    continue;
                }

                var ride = Data.Load[i];
                float part = (ride.Slot + 0.5f) / def.Slots;

                parcel.gameObject.SetActive(true);

                if (def.Lifts)
                {
                    // Up the shaft instead of along the floor, and the basket goes with the
                    // parcel that is highest, so the thing looks like it is doing the work.
                    float up = WorldBuilder.DeckTop * part;
                    parcel.localPosition = new Vector3(0f, 0.16f + up, 0f);

                    if (_plate != null && i == Data.Load.Count - 1)
                        _plate.localPosition = new Vector3(0f, 0.1f + up, 0f);
                }
                else
                {
                    float along = def.Length * part - def.Length / 2f;
                    parcel.localPosition = new Vector3(0f, 0.07f, along);
                }

                // The shape is built again only when something else is riding there. A line
                // that is running swaps a slot a few times a second, and building a log every
                // time would be a stutter you could see.
                if (!_carried[i].Equals(ride.Key))
                {
                    for (int c = parcel.childCount - 1; c >= 0; c--)
                        Object.Destroy(parcel.GetChild(c).gameObject);

                    // Across the belt, the way a board lies on a roller bed, and low enough
                    // that the goods do not hide the frame they ride on.
                    var look = ItemFactory.Look(ride.Key, parcel, Mathf.Min(def.Width, 0.46f));
                    look.localRotation = Quaternion.Euler(0f, 90f, 0f);

                    _carried[i] = ride.Key;
                }
            }
        }

        /// <summary>One colour per junction, so the shape is not the only difference.</summary>
        static Material Mark(Junction junction)
        {
            switch (junction)
            {
                case Junction.Merge:
                    return Materials.Flat("knoten_zusammen", new Color(0.4f, 0.6f, 0.8f));
                case Junction.Split:
                    return Materials.Flat("knoten_weiche", new Color(0.85f, 0.7f, 0.3f));
                case Junction.Sort:
                    return Materials.Flat("knoten_sortierer", new Color(0.7f, 0.45f, 0.75f));
                default:
                    return Materials.Metal;
            }
        }

        public void Light(bool hauling, bool fits)
        {
            if (_frame == null) return;

            _frame.sharedMaterial = hauling
                                    ? Materials.Flat(fits ? "rohbau_gruen" : "rohbau_rot",
                                                     fits ? new Color(0.4f, 0.7f, 0.45f)
                                                          : new Color(0.7f, 0.42f, 0.4f))
                                    : Materials.Metal;
        }
    }

    /// <summary>
    /// The bridge between the list of sections and the hall. One Update for all of them: build
    /// bodies, lay out parcels, clear the crank, and carry a section when somebody pushes it.
    ///
    /// It is also the world at the end of a belt: what the crate and the stand take, and where
    /// a parcel lands when there is nothing at all.
    /// </summary>
    public sealed class Belts : MonoBehaviour
    {
        /// <summary>
        /// Where a bought section is put down: the west side of the yard, so it lands neither
        /// in the sales stand nor among the delivered machines.
        /// </summary>
        public static readonly Vector2 Delivery = new Vector2(-1.4f, -5.2f);

        /// <summary>How high a section is bought. Table height, like everything else.</summary>
        public const float TableHeight = 0.9f;

        public static BeltThing Held { get; private set; }
        public static bool Hauling => Held != null;

        static float _heldYaw;
        static float _heldHeight = TableHeight;
        static float _oldX, _oldZ, _oldYaw, _oldHeight;
        static int _oldLevel;
        static bool _fits;
        static string _notice;

        static WorldEnds _ends;

        static string _said;
        static float _saidAt;

        /// <summary>What the last turn of a wrench did, for a few seconds.</summary>
        public static string Saying =>
            _said != null && Time.time - _saidAt < 3.5f ? _said : null;

        /// <summary>Said by a wrench, read by the display.</summary>
        public static void Say(string line)
        {
            _said = line;
            _saidAt = Time.time;
        }

        /// <summary>What a belt finds at its end besides machines and other belts.</summary>
        public static IBeltEnds Ends => _ends ?? (_ends = new WorldEnds());

        /// <summary>
        /// Forgets where the stores stand. Called when the hall changes, because a purchase
        /// can put a second box on the wall and a belt has to find that one too.
        /// </summary>
        public static void ForgetEnds() => _ends = null;

        readonly List<BeltThing> _bodies = new List<BeltThing>();
        Transform _yard;

        static readonly HashSet<Belt> Cranking = new HashSet<Belt>();

        /// <summary>Somebody is turning this one right now. Cleared again every frame.</summary>
        public static void Crank(Belt belt)
        {
            if (belt == null) return;

            belt.Cranked = true;
            Cranking.Add(belt);
        }

        /// <summary>
        /// The next thing a sorter can be set to, in the order the content data lists them,
        /// with nothing at all as the last step. A list in one place beats a panel with twenty
        /// buttons on a box the size of a crate.
        /// </summary>
        public static string Next(GameRuntime runtime, string wanted)
        {
            if (runtime == null) return "";

            var ids = new List<string>();

            // The sizes this works really turns: what its machines stand changed over to, and
            // what a machine makes when nobody has touched it. A sorter that offered all thirty
            // sizes would be a list nobody presses through.
            var sizes = new HashSet<string>();

            foreach (var machine in runtime.Company.Factory.All)
            {
                string size = Core.Production.Factory.SizeOf(runtime.Content, machine);
                if (!string.IsNullOrEmpty(size)) sizes.Add(size);
            }

            foreach (var pair in runtime.Content.Recipes)
                for (int o = 0; o < pair.Value.Output.Count; o++)
                {
                    var made = runtime.Content.Item(pair.Value.Output[o].Item);
                    if (made != null && !string.IsNullOrEmpty(made.Size)) sizes.Add(made.Size);
                }

            foreach (var pair in runtime.Content.Items)
            {
                var def = pair.Value;

                // Tools are carried, not sorted.
                if (def.Category == ItemCategory.Tool) continue;

                // A size nobody in this works makes is not worth a press.
                if (!string.IsNullOrEmpty(def.Size) && !sizes.Contains(def.Size)) continue;

                ids.Add(pair.Key);
            }

            if (ids.Count == 0) return "";

            int at = ids.IndexOf(wanted ?? "");
            if (at < 0) return ids[0];
            if (at + 1 >= ids.Count) return "";

            return ids[at + 1];
        }

        public static string Hint
        {
            get
            {
                if (Held == null) return null;
                if (_notice != null) return _notice;

                return (_fits ? Lang.T("haul.belt.put") : Lang.T("haul.belt.no"))
                       + Lang.T("haul.belt.keys");
            }
        }

        void Update()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return;

            Sync(runtime);
            BeltRun.Watch(runtime);
            Haul(runtime);
            Paint(runtime);

            // Everything that runs, runs here, in the loop that is already walking the belts.
            for (int i = 0; i < _bodies.Count; i++)
            {
                var body = _bodies[i];
                if (body == null || body.Data == null) continue;

                body.Run(Time.deltaTime, body.Data.Running);
                body.Carry();
            }

            // The crank is a key held down. Anything nobody held this frame stands still.
            if (Cranking.Count > 0) Cranking.Clear();
        }

        void Sync(GameRuntime runtime)
        {
            var belts = runtime.Company.Conveyors;

            for (int i = _bodies.Count - 1; i >= 0; i--)
            {
                var body = _bodies[i];
                if (body == null) { _bodies.RemoveAt(i); continue; }

                bool still = false;
                for (int b = 0; b < belts.Count; b++)
                    if (ReferenceEquals(belts.At(b), body.Data)) { still = true; body.Index = b; break; }

                if (still) continue;

                if (ReferenceEquals(Held, body)) Held = null;
                Object.Destroy(body.gameObject);
                _bodies.RemoveAt(i);
            }

            for (int b = 0; b < belts.Count; b++)
            {
                var data = belts.At(b);
                if (Body(data) != null) continue;

                var def = runtime.Content.Belt(data.KindId);
                if (def == null) continue;

                if (_yard == null)
                {
                    _yard = new GameObject(Lang.T("shop.transport")).transform;
                    _yard.SetParent(Bootstrap.WorldRoot, false);
                }

                var go = new GameObject(def.Name);
                go.transform.SetParent(_yard, false);

                var thing = go.AddComponent<BeltThing>();
                thing.Data = data;
                thing.Index = b;
                thing.Dress(def);

                _bodies.Add(thing);
            }

            for (int i = 0; i < _bodies.Count; i++)
            {
                var body = _bodies[i];
                if (body == null || body.Data == null) continue;
                if (ReferenceEquals(Held, body)) continue;

                body.transform.localPosition = new Vector3(body.Data.X, body.Data.Height, body.Data.Z);
                body.transform.localRotation = Quaternion.Euler(0f, body.Data.Yaw, 0f);
            }
        }

        BeltThing Body(Belt data)
        {
            for (int i = 0; i < _bodies.Count; i++)
                if (_bodies[i] != null && ReferenceEquals(_bodies[i].Data, data)) return _bodies[i];

            return null;
        }

        void Paint(GameRuntime runtime)
        {
            for (int i = 0; i < _bodies.Count; i++)
            {
                var body = _bodies[i];
                if (body == null) continue;

                body.Show(body.Def, runtime);
                body.Light(ReferenceEquals(Held, body), _fits);
            }
        }

        // ---- pushing a section ----------------------------------------------------------

        void Haul(GameRuntime runtime)
        {
            var player = Bootstrap.Player;
            if (player == null) return;

            if (Held == null)
            {
                if (InputGate.Blocked || Machines.Hauling || BeltRun.Busy) return;

                var target = Interactor.Target as BeltThing;
                if (target == null) return;

                if (Input.GetKeyDown(Keys.Wrench)) target.Wrench(player);
                else if (Input.GetKeyDown(Keys.Haul)) Grab(target);
                return;
            }

            if (InputGate.Mode == InputGate.State.Menu) { Give(); return; }

            if (Input.GetKeyDown(Keys.Turn)) _heldYaw = Factory.Quarter(_heldYaw + 90f);

            // Which floor it would lie on is which floor the person is standing on, and the
            // wheel moves it within that floor and not out of it.
            int level = player.transform.position.y > WorldBuilder.DeckTop - 1f
                        ? Core.Simulation.Walk.Deck : Core.Simulation.Walk.Ground;

            float floor = WorldBuilder.LevelHeight(level);

            if (_heldHeight < floor + 0.1f || _heldHeight > floor + 2.2f)
                _heldHeight = floor + TableHeight;

            float wheel = Input.GetAxis("Mouse ScrollWheel");
            if (wheel > 0.01f) _heldHeight = Mathf.Min(_heldHeight + 0.2f, floor + 2.2f);
            if (wheel < -0.01f) _heldHeight = Mathf.Max(_heldHeight - 0.2f, floor + 0.1f);

            var head = player.Head != null ? player.Head : player.transform;
            var ahead = head.forward;
            ahead.y = 0f;
            if (ahead.sqrMagnitude < 0.001f) ahead = Vector3.forward;
            ahead.Normalize();

            var spot = player.transform.position + ahead * 1.6f;

            Held.transform.localPosition = new Vector3(spot.x, _heldHeight, spot.z);
            Held.transform.localRotation = Quaternion.Euler(0f, _heldYaw, 0f);

            _fits = Fits(runtime, Held.Data, spot.x, spot.z, _heldYaw, _heldHeight, level);

            if (Input.GetKeyDown(Keys.Use) || Input.GetKeyDown(Keys.Haul))
                Put(spot.x, spot.z, level);
            else if (Input.GetKeyDown(Keys.Cancel)) Give();
        }

        void Grab(BeltThing target)
        {
            if (target == null || target.Data == null) return;

            if (NetGame.Pushed(target.Data))
            {
                Remark.Say(Lang.T("haul.taken"));
                return;
            }

            Held = target;
            _heldYaw = target.Data.Yaw;
            _heldHeight = target.Data.Height;
            _oldX = target.Data.X;
            _oldZ = target.Data.Z;
            _oldYaw = target.Data.Yaw;
            _oldHeight = target.Data.Height;
            _oldLevel = target.Data.Level;
            _notice = null;

            if (NetGame.IsGuest) NetGame.Ask(IntentKind.Haul, target.NetId);
        }

        void Put(float x, float z, int level)
        {
            if (Held == null) return;

            if (!_fits)
            {
                _notice = Lang.T("haul.belt.notice");
                return;
            }

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Settle, Held.NetId, Machines.Centimetres(x, z),
                            (int)(_heldYaw / 90f) | (Mathf.RoundToInt(_heldHeight * 100f) << 8)
                            | (level << 24));
            }
            else
            {
                Held.Data.X = x;
                Held.Data.Z = z;
                Held.Data.Level = level;
                Held.Data.Yaw = Factory.Quarter(_heldYaw);
                Held.Data.Height = _heldHeight;
            }

            _notice = null;
            Held = null;
        }

        void Give()
        {
            if (Held == null) return;

            if (NetGame.IsGuest)
                NetGame.Ask(IntentKind.Settle, Held.NetId, Machines.Centimetres(_oldX, _oldZ),
                            (int)(_oldYaw / 90f) | (Mathf.RoundToInt(_oldHeight * 100f) << 8)
                            | (_oldLevel << 24));

            Held.Data.Level = _oldLevel;
            Held.transform.localPosition = new Vector3(_oldX, _oldHeight, _oldZ);
            Held.transform.localRotation = Quaternion.Euler(0f, _oldYaw, 0f);
            Held = null;
            _notice = null;
        }

        /// <summary>
        /// Whether a section may lie there. Same rule as for machines, plus the height, which
        /// is what lets a chute run over a belt instead of into it.
        /// </summary>
        public static bool Fits(GameRuntime runtime, Belt belt, float x, float z, float yaw,
                                float height, int level = 0)
        {
            if (runtime == null || belt == null) return false;

            var def = runtime.Content.Belt(belt.KindId);
            if (def == null) return false;

            float width, depth;
            Conveyors.Area(def, yaw, out width, out depth);

            if (!Machines.Inside(x, z, width, depth, level)) return false;

            return runtime.Company.Conveyors.Free(runtime.Content, runtime.Company.Factory, def,
                                                  x, z, yaw, height, level, belt);
        }

        public static void Clear()
        {
            Held = null;
            _notice = null;
            Cranking.Clear();
        }

        /// <summary>
        /// The crate, the stand and the floor. The core asks where things can go, this answers
        /// for this world, and a parcel that nobody takes really does land on the ground.
        /// </summary>
        sealed class WorldEnds : IBeltEnds
        {
            Crate[] _crates;
            SalesStand _stand;
            ShippingRamp _ramp;

            public Inventory Taking(float x, float z, float height)
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null || runtime.Company == null) return null;

                // The box and the shelves are both the store, so a belt may meet either. The
                // frame in the yard is its own.
                if (_crates == null || _crates.Length == 0 || _crates[0] == null)
                    _crates = Object.FindObjectsByType<Crate>(FindObjectsSortMode.None);

                if (_stand == null) _stand = Object.FindAnyObjectByType<SalesStand>();

                if (_ramp == null) _ramp = Object.FindAnyObjectByType<ShippingRamp>();

                for (int i = 0; i < _crates.Length; i++)
                    if (Near(_crates[i], x, z)) return _crates[i].In(runtime.Company);
                if (Near(_stand, x, z)) return runtime.Company.Stand;
                if (Near(_ramp, x, z)) return runtime.Company.Ramp;

                // A belt may also start at a collection point out in the wood. That is the
                // whole line: harvester, landing, belt, hall.
                var stand = runtime.Company.Forest.Around(x, z);
                if (stand != null)
                {
                    var landing = runtime.Company.Landings.Of(stand.Id);
                    if (landing != null && Close(stand.X, stand.Z, x, z)) return landing.Store;
                }

                return null;
            }

            /// <summary>Within reach of a point, in the same measure as a thing.</summary>
            static bool Close(float ax, float az, float x, float z)
            {
                float dx = ax - x;
                float dz = az - z;

                // A landing is wider than a crate, so a belt may meet it anywhere on its deck.
                return dx * dx + dz * dz < 2.6f;
            }

            static bool Near(Component thing, float x, float z)
            {
                if (thing == null) return false;

                var at = thing.transform.position;
                float dx = at.x - x;
                float dz = at.z - z;

                return dx * dx + dz * dz < 1.2f;
            }

            /// <summary>
            /// The same places, asked for goods instead of room. The sales stand is in there
            /// too: a belt may take what is on display back into the works.
            /// </summary>
            public Inventory Giving(float x, float z, float height) => Taking(x, z, height);

            public void Falls(ItemKey key, int count, float x, float z, float height)
            {
                var where = new Vector3(x, height + 0.1f, z);

                // Really on the floor, so you trip over the mistake. As one heap: a belt that
                // ends nowhere does this all night.
                Grounds.Spill(key, count, where);
            }
        }
    }
}
