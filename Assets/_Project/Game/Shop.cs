using UnityEngine;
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

        public string Prompt(PlayerActor actor) => Open == this ? null : "[E] Werkzeugkatalog";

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
                Notice = "Reicht nicht";
                return false;
            }

            Notice = def.Name + " gekauft";
            runtime.Note("[Katalog] " + def.Name + " gekauft");

            // Some purchases are not a number but a thing standing in the hall.
            WorldBuilder.Fit(runtime);
            return true;
        }
    }
}
