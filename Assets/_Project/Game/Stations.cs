using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Economy;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The store. A full hand puts the stack in, an empty hand opens it and takes something out.
    /// </summary>
    public sealed class Crate : MonoBehaviour, IInteractable
    {
        public string Label = "Kiste";

        public static Crate Open { get; private set; }
        public static string Notice { get; private set; }

        public string Prompt(PlayerActor actor)
        {
            if (Open == this) return null;

            var runtime = GameRuntime.Instance;
            if (runtime == null) return Label;

            var pack = runtime.Company.Pack;
            if (pack.HasSelection)
                return "[E] " + runtime.Content.DisplayName(pack.SelectedKey) + " einlagern";

            int total = runtime.Company.Store.TotalItems;
            if (total == 0) return Label + ", leer";
            return "[E] " + Label + " öffnen, " + GameText.Pieces(total) + " drin";
        }

        public bool CanInteract(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (Open != null || runtime == null) return false;
            return runtime.Company.Pack.HasSelection || runtime.Company.Store.TotalItems > 0;
        }

        public void Interact(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            if (runtime.Company.Pack.HasSelection)
            {
                Store(runtime);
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

        /// <summary>Moves the whole held stack into the store.</summary>
        static void Store(GameRuntime runtime)
        {
            var pack = runtime.Company.Pack;
            var key = pack.SelectedKey;
            int count = pack.Slot.Count;

            int left = runtime.Company.Store.Add(key, count);
            if (left >= count)
            {
                runtime.Note("[Lager] voll");
                return;
            }

            int moved = count - left;
            runtime.Company.Pack.Items.Remove(key, moved);
            runtime.Note("[Lager] " + moved + "x " + runtime.Content.DisplayName(key) + " eingelagert");
        }

        /// <summary>Takes one piece out of the store into the pack.</summary>
        public static bool Take(ItemKey key)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            var player = Bootstrap.Player;
            if (player == null) return false;

            if (!runtime.Company.Store.Remove(key, 1))
            {
                Notice = "Nicht mehr da";
                return false;
            }

            if (player.Carry.Add(key, 1) > 0)
            {
                runtime.Company.Store.Add(key, 1);
                Notice = "Zu schwer, du trägst schon genug";
                return false;
            }

            runtime.Note("[Lager] " + runtime.Content.DisplayName(key) + " entnommen");
            return true;
        }
    }

    /// <summary>
    /// The stand out front. It sells what lies on it and nothing else. Putting goods out is the
    /// player's job until a shipping ramp takes it over.
    /// </summary>
    public sealed class SalesStand : MonoBehaviour, IInteractable
    {
        public static SalesStand Open { get; private set; }
        public static string Notice { get; private set; }

        public string Prompt(PlayerActor actor)
        {
            if (Open == this) return null;

            var runtime = GameRuntime.Instance;
            if (runtime == null) return "Verkaufsstand";

            var pack = runtime.Company.Pack;
            if (pack.HasSelection)
                return "[E] " + runtime.Content.DisplayName(pack.SelectedKey) + " auslegen";

            var value = Value(runtime);
            if (value.Cents <= 0) return "Verkaufsstand, nichts ausgelegt";
            return "[E] Stand öffnen, " + value + " ausgelegt";
        }

        public bool CanInteract(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (Open != null || runtime == null) return false;
            return runtime.Company.Pack.HasSelection || runtime.Company.Stand.TotalItems > 0;
        }

        public void Interact(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            if (runtime.Company.Pack.HasSelection)
            {
                Lay(runtime);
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

        /// <summary>Puts the held stack on the counter.</summary>
        static void Lay(GameRuntime runtime)
        {
            var pack = runtime.Company.Pack;
            var key = pack.SelectedKey;
            int count = pack.Slot.Count;

            int left = runtime.Company.Stand.Add(key, count);
            if (left >= count)
            {
                runtime.Note("[Stand] kein Platz mehr");
                return;
            }

            int moved = count - left;
            pack.Items.Remove(key, moved);
            runtime.Note("[Stand] " + moved + "x " + runtime.Content.DisplayName(key) + " ausgelegt");
        }

        /// <summary>Back off the counter into the pack, one piece at a time.</summary>
        public static bool TakeBack(ItemKey key)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            var player = Bootstrap.Player;
            if (player == null) return false;
            if (!runtime.Company.Stand.Remove(key, 1)) return false;

            if (player.Carry.Add(key, 1) > 0)
            {
                runtime.Company.Stand.Add(key, 1);
                Notice = "Zu schwer";
                return false;
            }

            return true;
        }

        public static Money Value(GameRuntime runtime)
        {
            var sum = Money.Zero;
            foreach (var slot in runtime.Company.Stand.Used())
                sum += Pricing.ValueOf(slot.Key, runtime.Content, slot.Count);
            return sum;
        }

        /// <summary>Sells everything on the counter.</summary>
        public static Money Sell()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return Money.Zero;

            var company = runtime.Company;
            var total = Value(runtime);
            if (total.Cents <= 0) return Money.Zero;

            int sold = 0;
            foreach (var slot in company.Stand.Used())
            {
                sold += slot.Count;
                if (slot.Key.ItemId == "dowel_8x40") company.DowelsSold += slot.Count;
            }

            company.Stand.Clear();
            company.Wallet.Earn(total);
            runtime.Note("[Verkauf] " + GameText.Pieces(sold) + " für " + total);
            Notice = GameText.Pieces(sold) + " verkauft";
            return total;
        }
    }
}
