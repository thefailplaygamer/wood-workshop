using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Economy;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The ramp in the yard. Anything laid on it is taken away and paid for, a piece at a time,
    /// without anybody pressing anything. It pays less than the counter, and that is the deal:
    /// the counter is worth your time, the ramp is worth your line.
    /// </summary>
    public sealed class ShippingRamp : MonoBehaviour, IInteractable, INetThing, ILocalWindow
    {
        public string NetId => "ramp";

        public static ShippingRamp Open { get; private set; }

        public string Prompt(PlayerActor actor)
        {
            if (Open == this) return null;

            var runtime = GameRuntime.Instance;
            if (runtime == null) return Lang.T("ui.ramp.title");

            int waiting = runtime.Company.Ramp.TotalItems;

            return waiting > 0
                   ? Lang.T("prompt.ramp", GameText.Pieces(waiting))
                   : Lang.T("prompt.ramp.empty");
        }

        public bool CanInteract(PlayerActor actor) => Open == null;

        public void Interact(PlayerActor actor)
        {
            if (GameRuntime.Instance == null) return;
            if (actor != null && !actor.IsLocal) return;

            Open = this;
            InputGate.Mode = InputGate.State.Menu;
        }

        public void Close()
        {
            Open = null;
            InputGate.Mode = InputGate.State.Play;
        }
    }
}
