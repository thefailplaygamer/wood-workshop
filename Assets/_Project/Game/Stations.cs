using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Economy;

namespace WoodWorkshop.Game
{
    /// <summary>Takes what the player carries into the shared store room.</summary>
    public sealed class Crate : MonoBehaviour, IInteractable
    {
        public string Label = "Kiste";

        public string Prompt(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (actor.Carry.IsCarrying) return "[E] " + actor.Carry.Held.DisplayName + " einlagern";
            int total = runtime != null ? runtime.Company.Store.TotalItems : 0;
            return Label + ": " + total;
        }

        public bool CanInteract(PlayerActor actor) => actor.Carry.IsCarrying;

        public void Interact(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || !actor.Carry.IsCarrying) return;

            var item = actor.Carry.Held;
            int left = runtime.Company.Store.Add(item.Key, 1);
            if (left > 0)
            {
                runtime.Note("[Lager] voll");
                return;
            }

            runtime.Note("[Lager] " + runtime.Content.DisplayName(item.Key) + " eingelagert");
            actor.Carry.Consume();
        }
    }

    /// <summary>Sells whatever sits in the store room. The customers from the design come in M1.</summary>
    public sealed class SalesStand : MonoBehaviour, IInteractable
    {
        public string Prompt(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return "Verkaufsstand";

            var value = StoreValue(runtime);
            if (value.Cents <= 0) return "Verkaufsstand, Lager leer";
            return "[E] Lager verkaufen, " + value;
        }

        public bool CanInteract(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            return runtime != null && StoreValue(runtime).Cents > 0;
        }

        public void Interact(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            var company = runtime.Company;
            var total = StoreValue(runtime);
            if (total.Cents <= 0) return;

            int sold = 0;
            foreach (var slot in company.Store.Used())
            {
                sold += slot.Count;
                if (slot.Key.ItemId == "dowel_8x40") company.DowelsSold += slot.Count;
            }

            company.Store.Clear();
            company.Wallet.Earn(total);
            runtime.Note("[Verkauf] " + GameText.Pieces(sold) + " für " + total);
        }

        static Money StoreValue(GameRuntime runtime)
        {
            var sum = Money.Zero;
            foreach (var slot in runtime.Company.Store.Used())
                sum += Pricing.ValueOf(slot.Key, runtime.Content, slot.Count);
            return sum;
        }
    }
}
