using System.Collections;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Minigames;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// A tree that can be chopped down. Every press is one swing. A marker runs back and forth,
    /// and a swing that lands in the middle counts double, so paying attention is worth more
    /// than hammering the key.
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
        /// easier again, so the tree asks for as much as the player can give.
        /// </summary>
        public RhythmBar Bar { get; } = new RhythmBar();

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
        readonly System.Collections.Generic.Dictionary<PlayerActor, float> _next =
            new System.Collections.Generic.Dictionary<PlayerActor, float>();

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
        /// How many trees are being worked on right now. The host sends the beat only while
        /// this is above zero, so a quiet forest costs nothing.
        /// </summary>
        public static int Busy { get; private set; }

        void Wake()
        {
            if (Started) return;
            Started = true;
            Busy++;
        }

        void Sleep()
        {
            if (!Started) return;
            Started = false;
            Busy--;
            if (Busy < 0) Busy = 0;
        }

        void OnDestroy() => Sleep();

        void Awake() => _full = Health;

        void Update()
        {
            if (!_falling && Started) Bar.Advance(Time.deltaTime);
        }

        /// <summary>On a guest: the beat and the state of the trunk as the host has them.</summary>
        public void Mirror(int level, float health)
        {
            // The answer to our own swing: a flash for a hit, a stuck axe for a miss.
            if (health < Health - 0.001f && Time.time - _swung < 1.2f)
            {
                bool sweet = !Started || level > Bar.Level;
                LastHitTime = Time.time;
                LastHitWasSweet = sweet;
                if (!sweet && Bootstrap.Player != null)
                    _next[Bootstrap.Player] = Time.time + MissCooldown - SwingCooldown;
                _swung = -10f;
            }

            Wake();
            Health = health;
            Bar.Follow(level, SweetCentre);
        }

        float _swung = -10f;

        /// <summary>
        /// On a guest: whether the axe is free, and where the marker stands for it. Nought
        /// means there is no marker yet, minus one that the axe is still on its way.
        /// </summary>
        public int Swung()
        {
            var me = Bootstrap.Player;
            if (_falling || me == null || Time.time < Next(me)) return -1;

            _next[me] = Time.time + SwingCooldown;
            _swung = Time.time;
            return Started ? 1 + Mathf.RoundToInt(Bar.Phase * 1000f) : 0;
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
            return axe ? Lang.T("prompt.fell.axe", name) : Lang.T("prompt.fell.fist", name);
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

        public void Interact(PlayerActor actor) => Swing(actor, -1f);

        /// <summary>
        /// One swing. Seen is where the marker stood for a guest, minus one for the marker
        /// that runs here. The wire bunches messages up, so a guest gets a little leeway.
        /// </summary>
        public void Swing(PlayerActor actor, float seen)
        {
            if (_falling || actor == null) return;
            if (Time.time < Next(actor) - (actor.IsLocal ? 0f : 0.15f)) return;
            if (!Mine(GameRuntime.Instance)) return;
            _next[actor] = Time.time + SwingCooldown;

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
            bool first = !Started;
            Wake();
            if (seen >= 0f) Bar.Put(seen);

            bool sweet = first || Bar.Strike();
            if (actor.IsLocal)
            {
                LastHitTime = Time.time;
                LastHitWasSweet = sweet;
            }

            if (!sweet) _next[actor] = Time.time + MissCooldown;

            Health -= BaseDamage * tool / hardness * (first ? 1f : (sweet ? 2f : 0.25f));

            // A swing that lands takes the edge off. A miss leaves the axe in the wood, which
            // does not sharpen it either.
            if (runtime != null)
                runtime.Company.Worked("fell_speed", runtime.Content, sweet ? 1f : 0.5f, hardness,
                                       Who(actor));
            Sounds.Play(sweet ? Sounds.Chop : Sounds.Clunk, transform.position + Vector3.up,
                        sweet ? 1f : 0.7f, sweet ? Random.Range(0.94f, 1.08f) : 1f);

            if (Health > 0f || runtime == null) return;

            // From here on it is down for everybody. The logs come once it lies.
            if (runtime.Company.Fell(NetId, WoodId)) Topple();
        }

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
