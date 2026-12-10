using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Net;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The collection point in a patch of wood. Logs lie here, either because somebody put
    /// them down or because the harvester cut them, and they leave by one of two ways: on the
    /// shoulder of whoever walks past, or on a belt that starts here.
    ///
    /// Taking is one press, not a window: out in the forest you load up and walk.
    /// </summary>
    public sealed class ForestLanding : MonoBehaviour, IInteractable, INetThing
    {
        /// <summary>Which patch this belongs to.</summary>
        public string StandId = "";

        public string NetId => "landing:" + StandId;

        /// <summary>Marks loading up at a landing on the wire.</summary>
        public const string LoadMark = "load:";

        /// <summary>The last word to the player, shown by the heads up display.</summary>
        public static string Notice { get; private set; }

        public string Prompt(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return null;

            var landing = runtime.Company.Landings.Of(StandId);
            if (landing == null) return null;

            int waiting = landing.Store.TotalItems;

            return waiting > 0
                   ? Lang.T("prompt.landing", GameText.Pieces(waiting))
                   : Lang.T("prompt.landing.empty");
        }

        public bool CanInteract(PlayerActor actor) => true;

        public void Interact(PlayerActor actor)
        {
            if (actor != null && !actor.IsLocal) return;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Use, LoadMark + StandId);
                return;
            }

            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            int took = Load(runtime.Company, StandId, runtime.Company.Pack, runtime.Company.CarryLimit);

            Notice = took > 0
                     ? Lang.T("note.landing.took", GameText.Pieces(took))
                     : Lang.T("note.landing.none");

            if (took > 0) Sounds.Play(Sounds.Tap, transform.position, 0.6f);
        }

        /// <summary>
        /// Moves what fits from a landing into a pack. Here and not in the component, because
        /// the host does the same for a guest who asked from the other end of the wire.
        /// </summary>
        public static int Load(CompanyState company, string standId, PlayerPack pack, float limit)
        {
            if (company == null || pack == null) return 0;

            var landing = company.Landings.Of(standId);
            if (landing == null) return 0;

            int took = 0;

            for (int slot = 0; slot < landing.Store.SlotCount; slot++)
            {
                var lying = landing.Store.Slot(slot);
                if (lying.IsEmpty) continue;

                int room = pack.RoomFor(lying.Key, limit);
                if (room <= 0) break;

                int want = room < lying.Count ? room : lying.Count;

                int taken = landing.Store.RemoveAt(slot, want);
                int over = pack.Add(lying.Key, taken, limit);

                // Whatever the pack would not take goes back on the pile.
                if (over > 0) landing.Store.AddAt(slot, lying.Key, over);

                took += taken - over;

                // A full pack ends the trip. What is left stays where it lies.
                if (over > 0) break;
            }

            return took;
        }
    }
}
