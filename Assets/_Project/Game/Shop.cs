using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Net;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The catalogue on the wall. Buying happens in the panel, this only holds the state of
    /// being open and keeps the purchase in one place.
    /// </summary>
    public sealed class Shop : MonoBehaviour, IInteractable, INetThing, ILocalWindow
    {
        public string NetId => "board";

        public static Shop Open { get; private set; }
        public static string Notice { get; private set; }

        public string Prompt(PlayerActor actor) => Open == this ? null : Lang.T("prompt.board");

        public bool CanInteract(PlayerActor actor) => Open == null;

        public void Interact(PlayerActor actor)
        {
            // The board is a window, and a window belongs to the person who pressed the key.
            if (actor != null && !actor.IsLocal) return;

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

        /// <summary>
        /// Marks a machine on the wire. The buy wish carries one name, and a machine is not an
        /// upgrade, so it says so.
        /// </summary>
        public const string MachineMark = "m:";

        /// <summary>
        /// Buys a machine. It is put down in the yard beside the door, and from there somebody
        /// pushes it to where it belongs. Delivered and not conjured onto the spot, because the
        /// workshop has no building mode.
        /// </summary>
        public static bool BuyMachine(string kindId)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            var def = runtime.Content.Machine(kindId);
            if (def == null) return false;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Buy, MachineMark + kindId);
                Notice = null;
                return true;
            }

            string note;
            var machine = runtime.Company.TryBuyMachine(def, Machines.Delivery.x, Machines.Delivery.y,
                                                        0f, out note);

            if (machine == null)
            {
                Notice = note ?? Lang.T("shop.short");
                return false;
            }

            Notice = Lang.T("shop.inyard.machine", def.Display);
            return true;
        }

        /// <summary>Marks a section of transport on the wire.</summary>
        public const string BeltMark = "b:";

        /// <summary>
        /// Buys one section of transport. Delivered into the yard like a machine, carried into
        /// place by hand, because transport is pulled and not painted.
        /// </summary>
        public static bool BuyBelt(string kindId)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            var def = runtime.Content.Belt(kindId);
            if (def == null) return false;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Buy, BeltMark + kindId);
                Notice = null;
                return true;
            }

            string note;
            var belt = runtime.Company.TryBuyBelt(def, Belts.Delivery.x, Belts.Delivery.y, 0f,
                                                  Belts.TableHeight, out note);

            if (belt == null)
            {
                Notice = note ?? Lang.T("shop.short");
                return false;
            }

            Notice = Lang.T("shop.inyard.belt", def.Display);
            return true;
        }

        public static bool Buy(string upgradeId)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            var def = runtime.Content.Upgrade(upgradeId);
            if (def == null) return false;

            // A guest asks and the answer comes with the next picture of the workshop.
            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Buy, upgradeId);
                Notice = null;
                return true;
            }

            if (!runtime.Company.TryBuyUpgrade(def))
            {
                Notice = Lang.T("shop.short");
                return false;
            }

            string what = def.Display;
            Notice = Lang.T("shop.done", what);
            runtime.Note(Lang.T("note.shop", what));

            // Some purchases are not a number but a thing standing in the hall.
            WorldBuilder.Fit(runtime);
            return true;
        }
    }
}
