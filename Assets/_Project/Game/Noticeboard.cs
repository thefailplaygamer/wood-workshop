using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Net;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The board beside the door. Offers from the trade hang here: take one, and the deadline
    /// means something, deliver it out of the box and it pays better than the stand ever does.
    ///
    /// The board itself belongs to the host. A guest asks, the host writes.
    /// </summary>
    public sealed class Noticeboard : MonoBehaviour, IInteractable, INetThing, ILocalWindow
    {
        /// <summary>There is one inside and one on the outer wall, and both show the same orders.</summary>
        public string Named = "board";

        public string NetId => Named;

        public static Noticeboard Open { get; private set; }
        public static string Notice { get; private set; }

        /// <summary>Marks taking an order on the wire.</summary>
        public const string TakeMark = "take:";

        /// <summary>Marks handing one over on the wire.</summary>
        public const string HandMark = "hand:";

        public string Prompt(PlayerActor actor)
        {
            if (Open == this) return null;

            var runtime = GameRuntime.Instance;
            if (runtime == null) return Lang.T("ui.board.title");

            int open = 0;
            int ready = 0;

            foreach (var order in runtime.Company.Orders.All)
            {
                if (!order.Taken) open++;
                else if (OrderBoard.Ready(order, runtime.Company)) ready++;
            }

            if (ready > 0) return Lang.T("prompt.board.ready", ready);

            return open > 0 ? Lang.T("prompt.board", open) : Lang.T("prompt.board.empty");
        }

        public bool CanInteract(PlayerActor actor) => Open == null;

        public void Interact(PlayerActor actor)
        {
            if (GameRuntime.Instance == null) return;
            if (actor != null && !actor.IsLocal) return;

            Open = this;
            Notice = null;
            InputGate.Mode = InputGate.State.Menu;
            Sounds.Play(Sounds.Tap, transform.position, 0.6f);
        }

        public void Close()
        {
            Open = null;
            Notice = null;
            InputGate.Mode = InputGate.State.Play;
        }

        /// <summary>Takes an offer on. Used by the window, the console and the tests.</summary>
        public static bool Take(string id)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Use, TakeMark + id);
                return true;
            }

            bool took = runtime.Company.Orders.Take(id, runtime.Company.Clock);
            var order = runtime.Company.Orders.Find(id);

            if (took && order != null)
                Notice = Lang.T("note.order.taken", Name(runtime, order));

            return took;
        }

        /// <summary>Hands a finished order over, out of the box.</summary>
        public static bool Hand(string id)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Use, HandMark + id);
                return true;
            }

            var order = runtime.Company.Orders.Find(id);
            if (order == null) return false;

            string name = Name(runtime, order);
            long pay = order.PayCents;
            var me = runtime.Company.Crew.Me;

            if (!runtime.Company.Orders.Hand(id, runtime.Company, runtime.Content)) return false;

            Sounds.Play(Sounds.Coin, Camera.main != null ? Camera.main.transform.position : Vector3.zero, 0.8f);
            Notice = Lang.T("note.order.handed", name, new Money(pay));
            runtime.Note(Lang.T("note.order.handed", name, new Money(pay)));
            NetGame.Announce(me, Lang.Pack("did.order", me.Name, new Money(pay)));
            return true;
        }

        /// <summary>What the order asks for, in words: count, wood, item and grade.</summary>
        public static string Name(GameRuntime runtime, Order order)
        {
            if (runtime == null || order == null) return "";

            return order.Count + " " + runtime.Content.DisplayName(order.Key);
        }

        /// <summary>The last step to what the order asks for, empty when there is none.</summary>
        public static string From(GameRuntime runtime, Order order)
        {
            if (runtime == null || order == null) return "";

            var origin = Origin.Of(order.Key, runtime.Company, runtime.Content);
            return origin == null ? "" : Lang.T("ui.board.from", runtime.Content.DisplayName(origin.From), origin.Place);
        }
    }
}
