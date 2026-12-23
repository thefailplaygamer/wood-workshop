using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Economy;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The store. It opens as a grid of slots, and things move in and out by dragging, so you
    /// decide what goes where instead of a key deciding for you.
    /// </summary>
    public sealed class Crate : MonoBehaviour, IInteractable, INetThing, ILocalWindow
    {
        /// <summary>
        /// Which box this is on the wire. The shelves reach into the same store, so there are
        /// two of these in a workshop and they cannot both be called crate.
        /// </summary>
        public string Id = "crate";

        public string NetId => Id;

        public string Label = "station.crate";

        /// <summary>
        /// The one thing this box takes, by item id, or empty for everything. The frame in
        /// the yard holds logs and nothing else, because what lies on it is also what you
        /// see from the road.
        /// </summary>
        public string Only = "";

        /// <summary>The line to say when something else is put in. A key, not a sentence.</summary>
        public string OnlyNote = "";

        /// <summary>The frame of logs in the yard is a store of its own, the shelves are not.</summary>
        public bool IsPile;

        /// <summary>What lies in this one.</summary>
        public Inventory In(CompanyState company) => IsPile ? company.Pile : company.Store;

        public Holder Holds => IsPile ? Holder.Pile : Holder.Store;

        public static Crate Open { get; private set; }
        public static string Notice { get; private set; }

        public string Prompt(PlayerActor actor)
        {
            if (Open == this) return null;

            var runtime = GameRuntime.Instance;
            if (runtime == null) return Label;

            int total = In(runtime.Company).TotalItems;
            string name = Lang.T(Label);
            if (total == 0) return Lang.T("prompt.crate.empty", name);
            return Lang.T("prompt.crate", name, GameText.Pieces(total));
        }

        public bool CanInteract(PlayerActor actor) => Open == null;

        public void Interact(PlayerActor actor)
        {
            if (GameRuntime.Instance == null) return;

            // A window only ever opens on the screen of the person who pressed the key.
            if (actor != null && !actor.IsLocal) return;

            Open = this;
            Notice = null;
            InputGate.Mode = InputGate.State.Menu;
            Sounds.Play(Sounds.Lid, transform.position, 0.7f);
        }

        public void Close()
        {
            Open = null;
            Notice = null;
            InputGate.Mode = InputGate.State.Play;
        }

        /// <summary>Moves the whole held stack into the store. Used by the console and by tests.</summary>
        public static void Store(GameRuntime runtime)
        {
            var pack = runtime.Company.Pack;
            var key = pack.SelectedKey;
            int count = pack.Slot.Count;

            int left = runtime.Company.Store.Add(key, count);
            if (left >= count)
            {
                runtime.Note(Lang.T("note.store.full"));
                return;
            }

            int moved = count - left;
            runtime.Company.Pack.Items.Remove(key, moved);
            runtime.Note(Lang.T("note.store.in", moved, runtime.Content.DisplayName(key)));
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
                Notice = Lang.T("hand.gone");
                return false;
            }

            if (player.Carry.Add(key, 1) > 0)
            {
                runtime.Company.Store.Add(key, 1);
                Notice = Lang.T("hand.heavy.much");
                return false;
            }

            runtime.Note(Lang.T("note.store.out", runtime.Content.DisplayName(key)));
            return true;
        }
    }

    /// <summary>
    /// The stand out front. It sells what lies on it and nothing else. Putting goods out is the
    /// player's job until a shipping ramp takes it over.
    /// </summary>
    public sealed class SalesStand : MonoBehaviour, IInteractable, INetThing, ILocalWindow
    {
        public string NetId => "stand";

        public static SalesStand Open { get; private set; }
        public static string Notice { get; private set; }

        public string Prompt(PlayerActor actor)
        {
            if (Open == this) return null;

            var runtime = GameRuntime.Instance;
            if (runtime == null) return Lang.T("ui.stand.title");

            var value = Value(runtime);
            if (value.Cents <= 0) return Lang.T("prompt.stand.empty");
            return Lang.T("prompt.stand", value);
        }

        public bool CanInteract(PlayerActor actor) => Open == null;

        public void Interact(PlayerActor actor)
        {
            if (GameRuntime.Instance == null) return;

            // A window only ever opens on the screen of the person who pressed the key.
            if (actor != null && !actor.IsLocal) return;

            Open = this;
            Notice = null;
            InputGate.Mode = InputGate.State.Menu;
            Sounds.Play(Sounds.Lid, transform.position, 0.7f);
        }

        public void Close()
        {
            Open = null;
            Notice = null;
            InputGate.Mode = InputGate.State.Play;
        }

        /// <summary>Puts the held stack on the counter. Used by the console and by tests.</summary>
        public static void Lay(GameRuntime runtime)
        {
            var pack = runtime.Company.Pack;
            var key = pack.SelectedKey;
            int count = pack.Slot.Count;

            int left = runtime.Company.Stand.Add(key, count);
            if (left >= count)
            {
                runtime.Note(Lang.T("note.stand.full"));
                return;
            }

            int moved = count - left;
            pack.Items.Remove(key, moved);
            runtime.Note(Lang.T("note.stand.out", moved, runtime.Content.DisplayName(key)));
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
                Notice = Lang.T("hand.heavy");
                return false;
            }

            return true;
        }

        public static Money Value(GameRuntime runtime)
        {
            var sum = Money.Zero;
            var company = runtime.Company;

            foreach (var slot in company.Stand.Used())
                sum += company.Market.Value(slot.Key, runtime.Content, company.Clock, slot.Count);

            return sum;
        }

        /// <summary>Sells everything on the counter.</summary>
        public static Money Sell(CrewMember who = null)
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

                // The trade remembers what it just took, and pays less for the next lot.
                company.Sold(slot.Key, slot.Count);
            }

            company.Stand.Clear();
            company.Wallet.Earn(total);
            var counter = FindFirstObjectByType<SalesStand>();
            Sounds.Play(Sounds.Coin, counter != null ? counter.transform.position : Vector3.zero, 0.8f);
            NetGame.Announce(who ?? company.Crew.Me,
                             Lang.Pack("did.sold", (who ?? company.Crew.Me).Name, sold, total));
            runtime.Note(Lang.T("note.sold", GameText.Pieces(sold), total));
            Notice = Lang.T("sold.notice", GameText.Pieces(sold));
            return total;
        }
    }
}
