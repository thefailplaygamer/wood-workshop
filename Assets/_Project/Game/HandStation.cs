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
    public sealed class HandStation : MonoBehaviour, IHoldInteractable
    {
        public string StationId = "bench";
        public string Label = "Werkbank";
        public string SpeedEffect = "";
        public Transform OutputPoint;

        /// <summary>Seconds of work one well timed stroke is worth.</summary>
        public float StrokeWork = 1.2f;
        /// <summary>How long a bad stroke blocks the next one.</summary>
        public float MissLock = 0.45f;

        float _progress;
        RecipeDef _running;
        Inventory _tray;
        float _lockout;
        ParticleSystem _chips;

        public float Progress => _progress;

        /// <summary>The timing bar. It keeps its level between pieces, like a skill does.</summary>
        public RhythmBar Bar { get; } = new RhythmBar();

        /// <summary>True while someone is actually working here.</summary>
        public bool Working => _running != null;
        public bool Stuck => Time.time < _lockout;

        public Inventory Tray
        {
            get
            {
                var runtime = GameRuntime.Instance;
                if (_tray == null && runtime != null) _tray = new Inventory(6, runtime.Content);
                return _tray;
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
            if (Match(actor) != null) return "[E] halten, Maus im Takt: " + Label;
            if (InTray > 0) return "[E] " + Label + " abräumen, " + GameText.Pieces(InTray) + " fertig";

            var runtime = GameRuntime.Instance;
            string needs = runtime != null ? NeedsText(runtime) : null;
            return needs == null ? Label : Label + ", braucht " + needs;
        }

        public bool CanInteract(PlayerActor actor) => Match(actor) != null;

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
            _running = Match(actor);
            _progress = 0f;

            var runtime = GameRuntime.Instance;
            if (_running != null && _chips == null && runtime != null)
                _chips = Chips.Build(transform.parent, Where(), runtime.Company.Pack.SelectedKey.WoodId);
        }

        public void Hold(PlayerActor actor, float deltaTime)
        {
            if (_running == null || !actor.Carry.IsCarrying) return;

            Bar.Advance(deltaTime);
            float duration = Duration(actor, _running);

            // Just holding on creeps along, so nobody is stuck if they cannot keep the rhythm.
            _progress += deltaTime / (duration * 5f);

            if (Input.GetMouseButtonDown(0) && !Stuck) Stroke(duration);

            if (_progress < 1f) return;

            Produce(actor, _running);
            _progress = 0f;
            _running = Match(actor);
        }

        /// <summary>One stroke, for tests and the console. The mouse goes through the same door.</summary>
        public void StrokeForTest()
        {
            if (_running != null) Stroke(Duration(null, _running));
        }

        void Stroke(float duration)
        {
            if (Bar.Strike())
            {
                _progress += StrokeWork / duration;
                Sounds.Play(Sounds.Stroke, Where(), 0.85f, Random.Range(0.94f, 1.1f));
                if (_chips != null)
                {
                    _chips.transform.position = Where();
                    _chips.Emit(Random.Range(4, 9));
                }
                return;
            }

            // A bad stroke jams the tool and costs a little of what was done.
            _progress = Mathf.Max(0f, _progress - 0.25f / duration);
            _lockout = Time.time + MissLock;
            Sounds.Play(Sounds.Clunk, Where(), 0.55f);
        }

        Vector3 Where() => OutputPoint != null ? OutputPoint.position : transform.position + Vector3.up * 0.9f;

        public void EndHold(PlayerActor actor)
        {
            _progress = 0f;
            _running = null;
            if (_chips != null) Destroy(_chips.gameObject);
            _chips = null;
        }

        RecipeDef Match(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || actor == null) return null;

            var pack = runtime.Company.Pack;
            if (!pack.HasSelection) return null;

            string carried = pack.SelectedKey.ItemId;
            foreach (var pair in runtime.Content.Recipes)
            {
                var recipe = pair.Value;
                if (recipe.Station != StationId) continue;
                if (recipe.Input.Count != 1 || recipe.Input[0].Count != 1) continue;
                if (recipe.Input[0].Item == carried) return recipe;
            }
            return null;
        }

        string NeedsText(GameRuntime runtime)
        {
            foreach (var pair in runtime.Content.Recipes)
            {
                var recipe = pair.Value;
                if (recipe.Station != StationId || recipe.Input.Count == 0) continue;
                var item = runtime.Content.Item(recipe.Input[0].Item);
                if (item != null) return item.Name;
            }
            return null;
        }

        float Duration(PlayerActor actor, RecipeDef recipe)
        {
            var runtime = GameRuntime.Instance;
            float hardness = 1f;
            float tool = 1f;

            if (runtime != null)
            {
                var wood = runtime.Content.Wood(runtime.Company.Pack.SelectedKey.WoodId);
                if (wood != null) hardness = wood.Hardness;
                if (!string.IsNullOrEmpty(SpeedEffect))
                    tool = runtime.Company.Multiplier(SpeedEffect, runtime.Content);
            }

            return Mathf.Max(recipe.Seconds * hardness / Mathf.Max(tool, 0.05f), 0.2f);
        }

        void Produce(PlayerActor actor, RecipeDef recipe)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            string woodId = runtime.Company.Pack.SelectedKey.WoodId;
            actor.Carry.Consume();

            int spare = 0;
            for (int o = 0; o < recipe.Output.Count; o++)
            {
                var amount = recipe.Output[o];
                var item = runtime.Content.Item(amount.Item);
                var key = new ItemKey(amount.Item, item != null && item.HasWood ? woodId : null);

                int left = actor.Carry.Add(key, amount.Count);
                if (left <= 0) continue;

                spare += left;
                var tray = Tray;
                if (tray != null) tray.Add(key, left);
            }

            runtime.Note(spare > 0
                ? "[" + Label + "] fertig, " + GameText.Pieces(spare) + " liegen bereit"
                : "[" + Label + "] fertig");
        }
    }
}
