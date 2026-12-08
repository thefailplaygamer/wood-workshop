using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Economy;

namespace WoodWorkshop.Game
{
    /// <summary>Takes what the player carries into the shared store room.</summary>
    /// <summary>
    /// The store. Full hands put something in, empty hands open it and take something out.
    /// </summary>
    public sealed class Crate : MonoBehaviour, IInteractable
    {
        public string Label = "Kiste";

        public static Crate Open { get; private set; }
        public static string Notice { get; private set; }

        public string Prompt(PlayerActor actor)
        {
            if (Open == this) return null;
            if (actor.Carry.IsCarrying) return "[E] " + actor.Carry.Held.DisplayName + " einlagern";

            var runtime = GameRuntime.Instance;
            int total = runtime != null ? runtime.Company.Store.TotalItems : 0;
            if (total == 0) return Label + ", leer";
            return "[E] " + Label + " öffnen, " + GameText.Pieces(total) + " drin";
        }

        public bool CanInteract(PlayerActor actor) =>
            Open == null && (actor.Carry.IsCarrying || Filled() > 0);

        public void Interact(PlayerActor actor)
        {
            if (actor.Carry.IsCarrying)
            {
                Store(actor);
                return;
            }

            Open = this;
            Notice = null;
            InputGate.Mode = InputGate.State.Menu;
        }

        public void Close()
        {
            Open = null;
            Notice = null;
            InputGate.Mode = InputGate.State.Play;
        }

        static int Filled()
        {
            var runtime = GameRuntime.Instance;
            return runtime != null ? runtime.Company.Store.TotalItems : 0;
        }

        void Store(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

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

        /// <summary>Takes one piece out of the store and puts it in the player's hands.</summary>
        public static bool Take(ItemKey key)
        {
            var runtime = GameRuntime.Instance;
            var player = Bootstrap.Player;
            if (runtime == null || player == null) return false;

            if (player.Carry.IsCarrying)
            {
                Notice = "Hände sind voll";
                return false;
            }

            if (!runtime.Company.Store.Remove(key, 1))
            {
                Notice = "Nicht mehr da";
                return false;
            }

            var item = ItemFactory.Spawn(key, player.transform.position + Vector3.up, null);
            if (!player.Carry.TryPickUp(item))
            {
                runtime.Company.Store.Add(key, 1);
                Object.Destroy(item.gameObject);
                Notice = "Geht gerade nicht";
                return false;
            }

            runtime.Note("[Lager] " + runtime.Content.DisplayName(key) + " entnommen");
            return true;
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
