using System.Collections.Generic;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Minigames;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// A place where one carried piece becomes another. Holding the key alone barely gets
    /// anywhere: the work happens on the strokes, one mouse click each, timed against the bar.
    /// Waiting for a progress bar is not handwork, and this is the step that later gets taken
    /// over by a machine.
    ///
    /// The recipe comes from the JSON files, so a new work step is a line of content, not a new
    /// script. What the pack cannot take stays in the station's tray instead of falling on the
    /// floor or vanishing into the store. Tapping the key with nothing in hand takes it back.
    /// </summary>
    public sealed class HandStation : MonoBehaviour, IHoldInteractable, INetThing
    {
        /// <summary>The name a guest uses for this station. The station id is already unique.</summary>
        public string NetId => StationId;

        public string StationId = "bench";
        public string Label = "station.bench";
        public string SpeedEffect = "";
        public Transform OutputPoint;

        /// <summary>
        /// How the work is done here. Beat is a marker to hit, and the green jumps after every
        /// hit, because a bench wants you to look at the mark. Pull is a two handed saw: left
        /// and right mouse button in turn, at a steady speed.
        /// </summary>
        public enum Motion { Beat, Pull }
        public Motion Move = Motion.Beat;

        /// <summary>Seconds of work one well timed stroke is worth.</summary>
        public float StrokeWork = 1.2f;
        /// <summary>How long a bad stroke blocks the next one.</summary>
        public float MissLock = 0.45f;
        /// <summary>Faster than this and the blade jams.</summary>
        public float MinGap = 0.13f;
        /// <summary>Slower than this and a stroke only counts in part.</summary>
        public float GoodGap = 0.45f;

        float _progress;
        RecipeDef _running;

        /// <summary>Who is working here, so their clothes count even on a guest's stroke.</summary>
        PlayerActor _hands;
        float _lockout;
        ParticleSystem _chips;

        public float Progress => _progress;

        /// <summary>
        /// Whose seat is at this bench, or minus one when nobody works here. On a guest it is
        /// the one the host named.
        /// </summary>
        public int Seat => NetGame.Away ? _seat
                           : _running == null || _hands == null ? -1
                           : Who(_hands) != null ? Who(_hands).Seat : 0;

        int _seat = -1;

        /// <summary>One bench, one pair of hands. True when they are not these.</summary>
        bool Taken(PlayerActor actor)
        {
            if (!NetGame.Away) return _running != null && _hands != null && !ReferenceEquals(_hands, actor);

            var me = Who(actor);
            return _seat >= 0 && me != null && _seat != me.Seat;
        }

        /// <summary>True while the one at this computer is the one working here.</summary>
        public bool Mine
        {
            get
            {
                if (!Working) return false;
                if (!NetGame.Away) return _hands != null && _hands.IsLocal;

                var me = Who(Bootstrap.Player);
                return me != null && _seat == me.Seat;
            }
        }

        /// <summary>
        /// The timing bar. Every piece starts it over: a fresh log should ask what the last
        /// one asked at the beginning, not carry on at the level where the last one ended.
        /// </summary>
        public RhythmBar Bar { get; } = new RhythmBar();

        /// <summary>True while someone is actually working here.</summary>
        public bool Working => _running != null || (NetGame.Away && _seat >= 0);
        public bool Stuck => Time.time < _lockout;

        /// <summary>Which way the saw goes next, so the view can say so. -1 pull, 1 push.</summary>
        public int NextSide => -_side;
        /// <summary>How good the last stroke was, for the gauge.</summary>
        public float LastStroke { get; private set; }

        int _side = 1;
        float _lastStrokeAt;

        public Inventory Tray
        {
            get
            {
                var runtime = GameRuntime.Instance;
                return runtime != null && runtime.Company != null ? runtime.Company.Tray(StationId) : null;
            }
        }

        public int InTray
        {
            get
            {
                var tray = Tray;
                return tray != null ? tray.TotalItems : 0;
            }
        }

        public string Prompt(PlayerActor actor)
        {
            if (Taken(actor)) return Lang.T("prompt.taken", Lang.T(Label));

            if (Match(actor) != null)
                return Move == Motion.Pull
                    ? Lang.T("prompt.hand.pull", Lang.T(Label))
                    : Lang.T("prompt.hand.mark", Lang.T(Label));
            if (InTray > 0)
                return Lang.T("prompt.hand.tray", Lang.T(Label), GameText.Pieces(InTray));

            var runtime = GameRuntime.Instance;
            string needs = runtime != null ? NeedsText(runtime) : null;
            return needs == null ? Lang.T(Label) : Lang.T("prompt.hand.needs", Lang.T(Label), needs);
        }

        public bool CanInteract(PlayerActor actor) => !Taken(actor) && Match(actor) != null;

        /// <summary>Tapping with nothing to work on empties the tray into the pack.</summary>
        public void Interact(PlayerActor actor)
        {
            var tray = Tray;
            if (tray == null || tray.TotalItems == 0) return;

            foreach (var slot in tray.Used())
            {
                int left = actor.Carry.Add(slot.Key, slot.Count);
                tray.Remove(slot.Key, slot.Count - left);
                if (left > 0) break;
                return;
            }
        }

        public void BeginHold(PlayerActor actor)
        {
            if (Taken(actor)) return;

            _hands = actor;
            _running = Match(actor);
            _progress = 0f;
            Bar.Reset();

            var runtime = GameRuntime.Instance;
            if (_running != null && _chips == null && runtime != null)
            {
                var pack = actor.Pack ?? runtime.Company.Pack;
                _chips = Chips.Build(transform.parent, Where(),
                                     pack != null ? pack.SelectedKey.WoodId : null);
            }
        }

        public void Hold(PlayerActor actor, float deltaTime)
        {
            if (_running == null || Taken(actor) || !actor.Carry.IsCarrying) return;

            _hands = actor;

            // Somebody reached for another slot. What is under the blade now is another piece.
            if (!ReferenceEquals(Match(actor), _running))
            {
                _running = Match(actor);
                _progress = 0f;
                Bar.Reset();
                return;
            }

            float duration = Duration(actor, _running);

            // Just holding on creeps along, so nobody is stuck if they cannot keep the rhythm.
            _progress += deltaTime / (duration * 5f);

            // A guest's strokes arrive as messages. Reading the mouse here would be the host's
            // mouse, working somebody else's saw. The beat runs for both, the work does not.
            if (Move != Motion.Pull) Bar.Advance(deltaTime);

            if (actor.IsLocal)
            {
                if (Move == Motion.Pull) Pull();
                else if (Input.GetMouseButtonDown(0) && !Stuck) Stroke(duration);
            }

            if (_progress < 1f) return;

            Produce(actor, _running);
            _progress = 0f;

            // The next piece out of the pack is a new piece of wood, and it starts where the
            // last one started.
            Bar.Reset();
            _running = Match(actor);
        }

        /// <summary>
        /// One stroke on the beat. The mouse, a guest and a test all come through here. A guest
        /// says where the marker stood on their screen, because that is what they aimed at.
        /// </summary>
        public void Beat(float seen = -1f)
        {
            if (_running == null || Stuck) return;

            if (seen >= 0f) Bar.Put(seen);
            Stroke(Duration(null, _running));
        }

        /// <summary>
        /// On a guest: what the host says about this bench. The marker itself keeps running
        /// here, see <see cref="Rehearse"/>.
        /// </summary>
        public void Mirror(int seat, float progress, int level, float centre, int side, float stroke,
                           bool stuck)
        {
            // Somebody new at the bench starts with a fresh piece.
            if (seat != _seat) Bar.Reset();

            _seat = seat;
            _progress = progress;
            Bar.Follow(level, centre);
            _side = side;
            LastStroke = stroke;
            _lockout = stuck ? Time.time + 0.15f : 0f;
        }

        /// <summary>On a guest: the marker runs on this screen, so it can be hit here.</summary>
        public void Rehearse(float deltaTime)
        {
            if (Move != Motion.Pull) Bar.Advance(deltaTime);
        }

        /// <summary>On a guest: how long since the last pull, counted here and not on the wire.</summary>
        public float Since()
        {
            float gap = Time.time - _lastStrokeAt;
            _lastStrokeAt = Time.time;
            return gap;
        }

        /// <summary>What the others have to know about the saw: its side and the last stroke.</summary>
        public int Side => _side;

        /// <summary>
        /// One saw stroke from the given side, -1 for pull and 1 for push. The mouse buttons go
        /// through the same door.
        /// </summary>
        public void PullSide(int side, float seen = -1f)
        {
            if (_running == null) return;

            int was = _side;

            // Two strokes of a guest can arrive in one message. How far apart they were is
            // something only the guest knows.
            float gap = seen >= 0f ? seen : Time.time - _lastStrokeAt;
            float duration = Duration(null, _running);

            if (side == was || gap < MinGap)
            {
                _progress = Mathf.Max(0f, _progress - 0.2f / duration);
                _lockout = Time.time + Jam();
                _lastStrokeAt = Time.time;
                LastStroke = 0f;
                Sounds.Play(Sounds.Clunk, Where(), 0.55f);
                return;
            }

            float part = gap <= GoodGap ? 1f : Mathf.Max(0.25f, GoodGap / gap);
            _side = side;
            _lastStrokeAt = Time.time;
            LastStroke = part;
            _progress += StrokeWork * part / duration;
            Bite(part);
        }

        void Stroke(float duration)
        {
            if (Bar.Strike())
            {
                _progress += StrokeWork / duration;
                Bar.Shuffle();
                Bite(1f);
                return;
            }

            // A bad stroke jams the tool and costs a little of what was done.
            _progress = Mathf.Max(0f, _progress - 0.25f / duration);
            _lockout = Time.time + Jam();
            Sounds.Play(Sounds.Clunk, Where(), 0.55f);
        }

        /// <summary>
        /// Two handed sawing: left and right mouse button in turn. The same side twice does
        /// nothing, hammering jams the blade, a steady pace cuts best.
        /// </summary>
        void Pull()
        {
            bool left = Input.GetMouseButtonDown(0);
            bool right = Input.GetMouseButtonDown(1);
            if (left || right) PullSide(left ? -1 : 1);
        }

        /// <summary>The sound and the chips of one stroke that landed.</summary>
        void Bite(float strength)
        {
            Sounds.Play(Sounds.Stroke, Where(), 0.5f + 0.4f * strength, Random.Range(0.94f, 1.1f));
            if (_chips == null) return;

            _chips.transform.position = Where();
            _chips.Emit(Mathf.RoundToInt(Random.Range(3f, 7f) * Mathf.Max(strength, 0.3f)));
        }

        Vector3 Where() => OutputPoint != null ? OutputPoint.position : transform.position + Vector3.up * 0.9f;

        public void EndHold(PlayerActor actor)
        {
            // Somebody who only waited here does not stop the one who works.
            if (actor != null && Taken(actor)) return;

            _progress = 0f;
            _running = null;
            _hands = null;
            if (_chips != null) Destroy(_chips.gameObject);
            _chips = null;
        }

        static CrewMember Who(PlayerActor actor) =>
            actor != null && actor.Carry != null ? actor.Carry.Member : null;

        RecipeDef Match(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || actor == null) return null;

            var pack = actor.Pack ?? runtime.Company.Pack;
            if (pack == null || !pack.HasSelection) return null;

            var held = pack.SelectedKey;
            foreach (var pair in runtime.Content.Recipes)
            {
                var recipe = pair.Value;
                if (recipe.Station != StationId) continue;
                if (recipe.Input.Count != 1 || recipe.Input[0].Count > pack.Slot.Count) continue;
                if (recipe.Input[0].Item != held.ItemId) continue;

                // A grade in the recipe is a demand. Sanding a dowel that is already waxed is
                // not work, it is damage.
                var wants = recipe.Input[0];
                if (!wants.TakesAnyGrade && wants.Quality != held.Quality) continue;

                return recipe;
            }
            return null;
        }

        /// <summary>Everything this bench takes. An offcut on the sawhorse is easy to miss.</summary>
        string NeedsText(GameRuntime runtime)
        {
            string all = null;
            var seen = new HashSet<string>();

            foreach (var pair in runtime.Content.Recipes)
            {
                var recipe = pair.Value;
                if (recipe.Station != StationId || recipe.Input.Count == 0) continue;
                var item = runtime.Content.Item(recipe.Input[0].Item);
                if (item == null || !seen.Add(item.Id)) continue;

                int many = recipe.Input[0].Count;
                string one = many > 1 ? Lang.T("count.of", many, item.Display) : item.Display;
                all = all == null ? one : Lang.T("prompt.hand.or", all, one);
            }

            return all;
        }

        float Duration(PlayerActor actor, RecipeDef recipe)
        {
            var runtime = GameRuntime.Instance;
            var who = actor ?? _hands;
            float hardness = 1f;
            float tool = 1f;

            if (runtime != null)
            {
                var pack = who != null ? who.Pack : runtime.Company.Pack;
                var wood = runtime.Content.Wood(pack != null ? pack.SelectedKey.WoodId : null);
                if (wood != null) hardness = wood.Hardness;
                if (!string.IsNullOrEmpty(SpeedEffect))
                    tool = runtime.Company.Power(SpeedEffect, runtime.Content, Who(who));

                // And what the person has on. A master's apron is worth a little here.
                tool *= Wearing.Factor(Core.Content.Workwear.Hand, who);

                // And the light. Hand work in a dark corner goes slower, which is the one
                // place the player feels a lamp instead of reading about it.
                if (!WorldBuilder.Lamplit(transform.position.x, transform.position.z))
                {
                    float dim = runtime.Content.Dark.Pace;
                    if (dim > 0.05f) tool *= dim;
                }
            }

            return Mathf.Max(recipe.Seconds * hardness / Mathf.Max(tool, 0.05f), 0.2f);
        }

        /// <summary>
        /// How long a bad stroke blocks the next one. Ear defenders halve it: what throws
        /// somebody off at a bench is the noise, not the wood.
        /// </summary>
        float Jam() => MissLock * Wearing.Factor(Core.Content.Workwear.Steady, _hands);

        void Produce(PlayerActor actor, RecipeDef recipe)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            var carried = actor.Pack ?? runtime.Company.Pack;
            string woodId = carried != null ? carried.SelectedKey.WoodId : null;
            var grade = carried != null ? carried.SelectedKey.Quality : Quality.None;

            // One piece of work, one bite out of the edge, harder wood a bigger one.
            if (!string.IsNullOrEmpty(SpeedEffect))
            {
                var worked = runtime.Content.Wood(woodId);
                runtime.Company.Worked(SpeedEffect, runtime.Content, 1f,
                                       worked != null ? worked.Hardness : 1f, Who(actor));
            }

            actor.Carry.Consume(recipe.Input[0].Count);

            int spare = 0;
            for (int o = 0; o < recipe.Output.Count; o++)
            {
                var amount = recipe.Output[o];
                var item = runtime.Content.Item(amount.Item);
                var key = new ItemKey(amount.Item, item != null && item.HasWood ? woodId : null,
                                      amount.KeepsGrade ? grade : amount.Quality);

                runtime.Company.Made(recipe, key, amount.Count, true);

                int left = actor.Carry.Add(key, amount.Count);
                if (left <= 0) continue;

                spare += left;
                var tray = Tray;
                if (tray != null) tray.Add(key, left);
            }

            runtime.Note(spare > 0
                ? Lang.T("note.hand.done.spare", Lang.T(Label), GameText.Pieces(spare))
                : Lang.T("note.hand.done", Lang.T(Label)));
        }
    }
}
