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
        public string NetId { get; set; } = "baum";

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
        float _nextSwing;
        bool _falling;

        /// <summary>Set for one moment after a swing so the view can flash.</summary>
        public static float LastHitTime { get; private set; }
        public static bool LastHitWasSweet { get; private set; }

        public float Remaining => _full <= 0f ? 0f : Health / _full;
        /// <summary>True while the axe is stuck after a miss.</summary>
        public bool Stuck => Time.time < _nextSwing;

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
        public void Mirror(int level, float phase, float health, bool started)
        {
            if (started) Wake(); else Sleep();
            Health = health;
            Bar.Overwrite(level, phase);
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
                       runtime.Company.ToolBonus("fell_speed", runtime.Content) > 1f;
            return axe ? Lang.T("prompt.fell.axe") : Lang.T("prompt.fell.fist");
        }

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
            if (_falling || Time.time < _nextSwing) return;
            if (!Mine(GameRuntime.Instance)) return;
            _nextSwing = Time.time + SwingCooldown;

            var runtime = GameRuntime.Instance;
            float hardness = 1f;
            float tool = 1f;
            if (runtime != null)
            {
                var wood = runtime.Content.Wood(WoodId);
                if (wood != null) hardness = wood.Hardness;
                tool = runtime.Company.Power("fell_speed", runtime.Content);

                // A hard hat is forest clothing, and whoever wears one swings like it.
                tool *= Wearing.Factor(Core.Content.Workwear.Fell, actor);
            }

            // The first swing just lands and wakes the bar up. After that a hit in the green
            // counts double and tightens the band, while a miss barely scratches the tree,
            // leaves the axe stuck for twice as long, and loosens the band again.
            bool first = !Started;
            Wake();

            bool sweet = first || Bar.Strike();
            LastHitTime = Time.time;
            LastHitWasSweet = sweet;
            if (!sweet) _nextSwing = Time.time + MissCooldown;

            Health -= BaseDamage * tool / hardness * (first ? 1f : (sweet ? 2f : 0.25f));

            // A swing that lands takes the edge off. A miss leaves the axe in the wood, which
            // does not sharpen it either.
            if (runtime != null)
                runtime.Company.Worked("fell_speed", runtime.Content, sweet ? 1f : 0.5f, hardness);
            Sounds.Play(sweet ? Sounds.Chop : Sounds.Clunk, transform.position + Vector3.up,
                        sweet ? 1f : 0.7f, sweet ? Random.Range(0.94f, 1.08f) : 1f);

            if (Health <= 0f) StartCoroutine(Fall());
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

            Sounds.Play(Sounds.Snap, transform.position + Vector3.up, 1f, 0.8f);

            float fallen = 0f;
            while (fallen < 86f)
            {
                float step = Mathf.Lerp(12f, 150f, fallen / 86f) * Time.deltaTime;
                transform.RotateAround(pivot, axis, step);
                fallen += step;
                yield return null;
            }

            var runtime = GameRuntime.Instance;
            if (runtime != null) runtime.Company.TreesFelled++;
            Sounds.Play(Sounds.Crash, transform.position, 1f);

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
                var log = ItemFactory.Spawn(new ItemKey("log", WoodId), at, transform.parent);
                log.transform.rotation = Quaternion.LookRotation(transform.up) * Quaternion.Euler(90f, 0f, 0f);
                log.MakePhysical(transform.up * Random.Range(0.6f, 1.8f) + Vector3.up * 0.5f,
                                 Random.insideUnitSphere * 2.5f);
            }

            // The spot does not stay bare. A sapling takes over and grows back to full size.
            if (Grove.Instance != null) Grove.Instance.Plant(pivot, TrunkHeight, WoodId, SectorId);

            if (runtime != null) runtime.Note(Lang.T("note.felled", LogCount));
            Destroy(gameObject);
        }
    }
}
