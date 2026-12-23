using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Net;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The grindstone in the corner. You hold the tool against the wheel and the edge comes
    /// back. Nothing automatic about it: a blunt axe is a reason to walk over there, which is
    /// the point of tools going blunt at all.
    ///
    /// Which tool gets sharpened is the one in your hand, so the choice is the hotbar and not
    /// a menu.
    /// </summary>
    public sealed class Grindstone : MonoBehaviour, IHoldInteractable, INetThing
    {
        public string NetId { get; set; } = "grindstone";

        /// <summary>Edge per second at the wheel. A whole tool takes a few seconds.</summary>
        public const float Rate = 0.22f;

        /// <summary>Turns while somebody holds a tool against it, for the sound and the look.</summary>
        public bool Turning { get; private set; }

        Transform _wheel;
        float _shown;

        public float Progress => _shown;

        void Awake()
        {
            _wheel = transform.Find("Wheel");
        }

        void Update()
        {
            if (_wheel != null && Turning)
                _wheel.Rotate(Vector3.forward, 540f * Time.deltaTime, Space.Self);

            // Turning is set by the hold and cleared here, so letting go stops the wheel even
            // when the one holding it was a guest who left.
            Turning = false;
        }

        /// <summary>The tool in this person's hand, or null when they hold something else.</summary>
        public static ItemDef Tool(PlayerActor actor, GameRuntime runtime)
        {
            if (actor == null || runtime == null) return null;

            var pack = actor.Pack;
            if (pack == null || !pack.HasSelection) return null;

            var def = runtime.Content.Item(pack.SelectedKey.ItemId);

            return def != null && def.BluntPerUse > 0f ? def : null;
        }

        public bool CanInteract(PlayerActor actor) => true;

        public string Prompt(PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            var tool = Tool(actor, runtime);

            if (tool == null) return Lang.T("prompt.grind.empty");

            float edge = runtime.Company.Edge(tool.Id);

            if (ReferenceEquals(Interactor.Holding, this))
                return Lang.T("prompt.grind.going", tool.Display, (int)(edge * 100f));

            return edge >= 0.999f
                   ? Lang.T("prompt.grind.sharp", tool.Display)
                   : Lang.T("prompt.grind", tool.Display, (int)(edge * 100f));
        }

        public void Interact(PlayerActor actor) { }

        public void BeginHold(PlayerActor actor) { }

        /// <summary>Until the edge is back, or somebody puts the tool away.</summary>
        public bool Lasts(PlayerActor actor)
        {
            var tool = Tool(actor, GameRuntime.Instance);
            return tool != null && GameRuntime.Instance.Company.Edge(tool.Id) < 0.999f;
        }

        public void Hold(PlayerActor actor, float deltaTime)
        {
            var runtime = GameRuntime.Instance;
            var tool = Tool(actor, runtime);
            if (tool == null) return;

            float edge = runtime.Company.Edge(tool.Id);
            _shown = edge;

            if (edge >= 0.999f) return;

            Turning = true;

            // A guest asks and the host turns the number, so two people at one wheel cannot
            // sharpen the same axe twice.
            if (NetGame.IsGuest) return;

            float speed = Rate * runtime.Company.Multiplier("grind_speed", runtime.Content);
            float got = runtime.Company.Sharpen(tool.Id, speed * deltaTime);

            _shown = runtime.Company.Edge(tool.Id);

            if (got > 0f) Sounds.Play(Sounds.Spin, transform.position, 0.45f, 1.6f);

            if (_shown >= 0.999f) runtime.Note(Lang.T("note.grind.done", tool.Display));
        }

        public void EndHold(PlayerActor actor) => Turning = false;
    }
}
