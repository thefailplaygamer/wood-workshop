using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Minigames;
using WoodWorkshop.Net;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// A tree that can be chopped down. Every press is one swing. A marker runs back and forth,
    /// and a swing that lands in the middle counts double, so paying attention is worth more
    /// than hammering the key.
    ///
    /// A guest's swing lands on their own screen at once and travels to the host, who does the
    /// same sum and has the last word about the trunk.
    ///
    /// Named FellableTree because UnityEngine already has a Tree.
    /// </summary>
    public sealed class FellableTree : MonoBehaviour, IInteractable, INetThing
    {
        /// <summary>Set when the tree is built, so a guest can name the one it is chopping.</summary>
        public string NetId { get; set; } = "";

        public string WoodId = "spruce";

        /// <summary>The piece of forest this tree stands in, for the right it needs.</summary>
        public string SectorId = "home";
        public float Health = 140f;
        public int LogCount = 2;
        public float TrunkHeight = 6f;

        public const float SweetCentre = 0.5f;
        const float SwingCooldown = 0.5f;
        /// <summary>A swing that misses leaves the axe stuck for this long.</summary>
        const float MissCooldown = 0.95f;
        const float BaseDamage = 12f;

        /// <summary>
        /// The timing bar. Every hit in the green makes the next one harder, every miss makes it
        /// easier again, so the tree asks for as much as the player can give. This one belongs
        /// to whoever sits at this computer. Everybody else at the same tree has their own, or
        /// one person's hit would make the green jump for the other.
        /// </summary>
        public RhythmBar Bar { get; } = new RhythmBar();

        readonly Dictionary<PlayerActor, RhythmBar> _others = new Dictionary<PlayerActor, RhythmBar>();

        RhythmBar BarOf(PlayerActor actor)
        {
            if (actor.IsLocal) return Bar;

            RhythmBar bar;
            if (!_others.TryGetValue(actor, out bar)) _others[actor] = bar = new RhythmBar();
            return bar;
        }

        public int Hits => Bar.Level;
        public float SweetHalf => Bar.Half;
        public float SweetPhase => Bar.Phase;
        public bool InSweetSpot => Bar.InBand;

        float _full;
        bool _falling;

        /// <summary>True from the last swing until the logs lie there.</summary>
        public bool Falling => _falling;

        /// <summary>
        /// When whoever swings may swing again. Everybody has an axe of their own, so two at
        /// the same tree are twice as fast.
        /// </summary>
        readonly Dictionary<PlayerActor, float> _next = new Dictionary<PlayerActor, float>();

        float Next(PlayerActor actor)
        {
            float at;
            return actor != null && _next.TryGetValue(actor, out at) ? at : 0f;
        }

        /// <summary>Set for one moment after a swing so the view can flash.</summary>
        public static float LastHitTime { get; private set; }
        public static bool LastHitWasSweet { get; private set; }

        public float Remaining => _full <= 0f ? 0f : Health / _full;
        /// <summary>True while the axe is stuck after a miss.</summary>
        public bool Stuck => Time.time < Next(Bootstrap.Player);

        /// <summary>
        /// The bar only starts once somebody has actually hit the tree. A marker running on a
        /// tree nobody is working on is noise, and the first swing should be a free one.
        /// </summary>
        public bool Started { get; private set; }

        /// <summary>
        /// The trees somebody has hit so far. The host tells about these and not about the
        /// other two hundred, so a quiet forest costs nothing.
        /// </summary>
        public static readonly List<FellableTree> Touched = new List<FellableTree>();

        void Wake()
        {
            if (Started) return;
            Started = true;
            Touched.Add(this);
        }

        void Sleep()
        {
            if (!Started) return;
            Started = false;
            Touched.Remove(this);
        }

        void OnDestroy() => Sleep();

        void Awake() => _full = Health;

        void Update()
        {
            if (!_falling && Started) Bar.Advance(Time.deltaTime);
        }

        /// <summary>
        /// On a guest: the trunk as the host has it, less what we have taken out of it since.
        /// </summary>
        public void Mirror(float health)
        {
            foreach (var cut in _owed) if (ReferenceEquals(cut.Tree, this)) health -= cut.Took;

            Wake();
            Health = Mathf.Max(health, 0f);
        }

        struct Cut
        {
            public FellableTree Tree;
            public float Took;
        }

        /// <summary>On a guest: the swings the host has not answered yet, oldest first.</summary>
        static readonly Queue<Cut> _owed = new Queue<Cut>();
        static int _sent;

        /// <summary>On a guest: the host has worked through this many of our swings.</summary>
        public static void Answered(int swings)
        {
            while (_owed.Count > 0 && _sent - _owed.Count < swings) _owed.Dequeue();
        }

        /// <summary>A new workshop, and nobody has swung anything in it yet.</summary>
        public static void Forget()
        {
            _owed.Clear();
            _sent = 0;
        }

        public string Prompt(PlayerActor actor)
        {
            if (_falling) return null;

            var runtime = GameRuntime.Instance;

            if (!Mine(runtime))
            {
                var sector = runtime.Content.Sector(SectorId);
                return Lang.T("prompt.tree.notyours",
                              sector != null ? sector.Display : SectorId);
            }

            bool axe = runtime != null &&
                       runtime.Company.ToolBonus("fell_speed", runtime.Content, Who(actor)) > 1f;
            var wood = runtime != null ? runtime.Content.Wood(WoodId) : null;
            string name = wood != null ? wood.Display : WoodId;
            return axe || Carries(actor, runtime)
                ? Lang.T("prompt.fell.axe", name)
                : Lang.T("prompt.fell.fist", name);
        }

        /// <summary>An axe in the pack counts, the first swing takes it into the hand.</summary>
        static bool Carries(PlayerActor actor, GameRuntime runtime)
        {
            var pack = actor != null ? actor.Pack : null;
            if (pack == null || runtime == null) return false;

            for (int i = 0; i < pack.Items.SlotCount; i++)
            {
                var slot = pack.Items.Slot(i);
                var def = slot.IsEmpty ? null : runtime.Content.Item(slot.Key.ItemId);
                if (def != null && def.Tool == "fell_speed") return true;
            }

            return false;
        }

        static CrewMember Who(PlayerActor actor) =>
            actor != null && actor.Carry != null ? actor.Carry.Member : null;

        /// <summary>
        /// Whether this forest belongs to the firm. A sector with no right named always did,
        /// and that is the one behind the hall.
        /// </summary>
        public bool Mine(GameRuntime runtime)
        {
            if (runtime == null || runtime.Company == null) return false;

            var sector = runtime.Content.Sector(SectorId);
            if (sector == null || string.IsNullOrEmpty(sector.Right)) return true;

            return runtime.Company.IsUnlocked(sector.Right);
        }

        public bool CanInteract(PlayerActor actor) => !_falling && Mine(GameRuntime.Instance);

        public void Interact(PlayerActor actor)
        {
            Reach(actor);
            Swing(actor, Started ? Aim.Pack(Bar.Beside) : 0);
        }

        /// <summary>
        /// Takes the axe into the hand if one is in the pack. Nobody with an axe on them wants
        /// to beat a tree with a log.
        /// </summary>
        static void Reach(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            var pack = actor != null ? actor.Pack : null;
            if (runtime == null || pack == null || !actor.IsLocal) return;

            int best = -1;
            float worth = 1f;
            for (int i = 0; i < pack.Items.SlotCount; i++)
            {
                var slot = pack.Items.Slot(i);
                var def = slot.IsEmpty ? null : runtime.Content.Item(slot.Key.ItemId);
                if (def == null || def.Tool != "fell_speed") continue;

                // Whoever holds one already chose it.
                if (i == pack.Selected) return;
                if (def.ToolValue <= worth) continue;

                best = i;
                worth = def.ToolValue;
            }

            if (best >= 0) actor.Carry.Select(best);
        }

        /// <summary>
        /// One swing. Seen is how far beside the green the marker stood for whoever swings, and
        /// nought when there was no marker yet. The wire bunches messages up, so a guest gets a
        /// little leeway.
        /// </summary>
        public bool Swing(PlayerActor actor, int seen)
        {
            if (_falling || actor == null) return false;
            if (Time.time < Next(actor) - (actor.IsLocal ? 0f : HandStation.Leeway)) return false;
            if (!Mine(GameRuntime.Instance)) return false;

            // Cut through already, only the host has not said so yet.
            bool ahead = NetGame.IsGuest && actor.IsLocal;
            if (ahead && Health <= 0f) return false;

            float from = Mathf.Max(Time.time, Next(actor));
            _next[actor] = from + SwingCooldown;

            var runtime = GameRuntime.Instance;
            float hardness = 1f;
            float tool = 1f;
            if (runtime != null)
            {
                var wood = runtime.Content.Wood(WoodId);
                if (wood != null) hardness = wood.Hardness;
                tool = runtime.Company.Power("fell_speed", runtime.Content, Who(actor));

                // A hard hat is forest clothing, and whoever wears one swings like it.
                tool *= Wearing.Factor(Core.Content.Workwear.Fell, actor);
            }

            // The first swing just lands and wakes the bar up. After that a hit in the green
            // counts double and tightens the band, while a miss barely scratches the tree,
            // leaves the axe stuck for twice as long, and loosens the band again.
            bool first = seen <= 0;
            Wake();

            bool sweet = first || BarOf(actor).Strike(Aim.Unpack(seen));
            if (actor.IsLocal)
            {
                LastHitTime = Time.time;
                LastHitWasSweet = sweet;
                actor.Swing(sweet ? 0f : MissCooldown - SwingCooldown);
            }

            if (!sweet) _next[actor] = from + MissCooldown;

            float took = BaseDamage * tool / hardness * (first ? 1f : (sweet ? 2f : 0.25f));
            Health -= took;

            Sounds.Play(sweet ? Sounds.Chop : Sounds.Clunk, transform.position + Vector3.up,
                        sweet ? 1f : 0.7f, sweet ? Random.Range(0.94f, 1.08f) : 1f);

            if (ahead)
            {
                if (Health < 0f) Health = 0f;
                _sent++;
                _owed.Enqueue(new Cut { Tree = this, Took = took });
                NetGame.Ask(IntentKind.Use, NetId, seen, SwingMark);
                return true;
            }

            // A swing that lands takes the edge off. A miss leaves the axe in the wood, which
            // does not sharpen it either.
            if (runtime != null)
                runtime.Company.Worked("fell_speed", runtime.Content, sweet ? 1f : 0.5f, hardness,
                                       Who(actor));

            if (Health > 0f || runtime == null) return true;

            // From here on it is down for everybody. The logs come once it lies.
            if (runtime.Company.Fell(NetId, WoodId)) Topple();
            NetGame.Touch();
            return true;
        }

        /// <summary>Says that a press was a swing, so the host can count them.</summary>
        public const int SwingMark = 1;

        /// <summary>
        /// Lets the tree come down. The host does it when the last swing lands, a guest when it
        /// hears that the tree is on the list.
        /// </summary>
        public void Topple()
        {
            if (!_falling) StartCoroutine(Fall());
        }

        IEnumerator Fall()
        {
            _falling = true;
            Sleep();

            // A tree that is coming down is no longer swaying in the wind.
            Wind.Let(transform);

            // The trunk stops being solid the moment it tips. Standing it is something to
            // walk around, falling it would shove whoever swung the axe through a wall.
            var solid = GetComponent<Collider>();
            if (solid != null) solid.enabled = false;

            Vector3 pivot = transform.position;
            Vector3 axis = Vector3.Cross(Vector3.up, Random.insideUnitSphere.normalized + Vector3.right * 0.1f).normalized;
            if (axis.sqrMagnitude < 0.01f) axis = Vector3.right;

            // Everybody sees it fall for themselves, so everybody hears their own.
            Sounds.Here(Sounds.Snap, transform.position + Vector3.up, 1f, 0.8f);

            float fallen = 0f;
            while (fallen < 86f)
            {
                float step = Mathf.Lerp(12f, 150f, fallen / 86f) * Time.deltaTime;
                transform.RotateAround(pivot, axis, step);
                fallen += step;
                yield return null;
            }

            var runtime = GameRuntime.Instance;
            Sounds.Here(Sounds.Crash, transform.position, 1f);

            // The ground takes it. How much you feel depends on how close you stand.
            var eye = Camera.main;
            if (eye != null)
            {
                float away = (eye.transform.position - transform.position).magnitude;
                if (away < 26f) Haze.Jolt(Mathf.Lerp(0.06f, 0.004f, away / 26f), 0.6f);
            }

            yield return new WaitForSeconds(0.4f);

            // The trunk breaks into logs where it came down, and they roll on from there.
            Vector3 along = transform.up * (TrunkHeight * 0.45f);
            for (int i = 0; i < LogCount; i++)
            {
                Vector3 at = pivot + along * (0.5f + i * 0.7f) + Vector3.up * 0.6f;
                Grounds.Drop(new ItemKey("log", WoodId), 1, at,
                             transform.up * Random.Range(0.6f, 1.8f) + Vector3.up * 0.5f,
                             Random.insideUnitSphere * 2.5f,
                             Quaternion.LookRotation(transform.up) * Quaternion.Euler(90f, 0f, 0f));
            }

            if (runtime != null && !NetGame.Away) runtime.Note(Lang.T("note.felled", LogCount));

            // The spot does not stay bare, the grove puts a sapling on it.
            Destroy(gameObject);
        }
    }
}
