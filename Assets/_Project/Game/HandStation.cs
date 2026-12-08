using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// A place where one carried thing becomes another by holding a key. The recipe comes from
    /// the JSON files, so a new work step is a line of content, not a new script. Hardness slows
    /// the work down, tool upgrades speed it up.
    /// </summary>
    public sealed class HandStation : MonoBehaviour, IHoldInteractable
    {
        public string StationId = "bench";
        public string Label = "Werkbank";
        /// <summary>Which upgrade effect makes this station faster.</summary>
        public string SpeedEffect = "";
        public Transform OutputPoint;

        float _progress;
        RecipeDef _running;

        public float Progress => _progress;

        public string Prompt(PlayerActor actor)
        {
            var recipe = Match(actor);
            if (recipe != null) return "[E] halten: " + Label;

            var runtime = GameRuntime.Instance;
            string needs = runtime != null ? NeedsText(runtime) : null;
            return needs == null ? Label : Label + ", braucht " + needs;
        }

        public bool CanInteract(PlayerActor actor) => Match(actor) != null;

        public void Interact(PlayerActor actor)
        {
        }

        public void BeginHold(PlayerActor actor)
        {
            _running = Match(actor);
            _progress = 0f;
        }

        public void Hold(PlayerActor actor, float deltaTime)
        {
            if (_running == null || !actor.Carry.IsCarrying) return;

            _progress += deltaTime / Duration(actor, _running);
            if (_progress < 1f) return;

            Produce(actor, _running);
            _progress = 0f;
            _running = Match(actor);
        }

        public void EndHold(PlayerActor actor)
        {
            _progress = 0f;
            _running = null;
        }

        RecipeDef Match(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || actor == null || !actor.Carry.IsCarrying) return null;

            string carried = actor.Carry.Held.Key.ItemId;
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
                var wood = runtime.Content.Wood(actor.Carry.Held.Key.WoodId);
                if (wood != null) hardness = wood.Hardness;
                if (!string.IsNullOrEmpty(SpeedEffect))
                    tool = runtime.Company.Multiplier(SpeedEffect, runtime.Content);
            }

            float seconds = recipe.Seconds * hardness / Mathf.Max(tool, 0.05f);
            return Mathf.Max(seconds, 0.2f);
        }

        void Produce(PlayerActor actor, RecipeDef recipe)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            string woodId = actor.Carry.Held.Key.WoodId;
            actor.Carry.Consume();

            Vector3 around = OutputPoint != null
                ? OutputPoint.position
                : transform.position + transform.forward * 0.9f + Vector3.up * 0.9f;

            for (int o = 0; o < recipe.Output.Count; o++)
            {
                var amount = recipe.Output[o];
                var item = runtime.Content.Item(amount.Item);
                var key = new ItemKey(amount.Item, item != null && item.HasWood ? woodId : null);

                // The main product lands on the floor where you can pick it up. Chips and
                // offcuts go straight into the store, otherwise the workshop drowns in clutter.
                if (o == 0)
                {
                    for (int i = 0; i < amount.Count; i++)
                        ItemFactory.SpawnOnGround(key, around + Random.insideUnitSphere * 0.25f, transform.parent);
                }
                else
                {
                    runtime.Company.Store.Add(key, amount.Count);
                }
            }

            runtime.Note("[" + Label + "] " + recipe.Id + " fertig");
        }
    }
}
