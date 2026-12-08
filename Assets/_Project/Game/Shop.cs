using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The catalogue on the wall. Buying happens in the panel, this only holds the state of
    /// being open and keeps the purchase in one place.
    /// </summary>
    public sealed class Shop : MonoBehaviour, IInteractable
    {
        public static Shop Open { get; private set; }
        public static string Notice { get; private set; }

        public string Prompt(PlayerActor actor) => Open == this ? null : "[E] Werkzeugkatalog";

        public bool CanInteract(PlayerActor actor) => Open == null;

        public void Interact(PlayerActor actor)
        {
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

            if (!runtime.Company.TryBuyUpgrade(def))
            {
                Notice = "Reicht nicht";
                return false;
            }

            Notice = def.Name + " gekauft";
            runtime.Note("[Katalog] " + def.Name + " gekauft");
            return true;
        }
    }
}
