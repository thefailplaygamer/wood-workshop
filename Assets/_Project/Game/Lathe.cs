using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Minigames;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The lathe. A blank spins, the chisel follows the mouse along it, and material only comes
    /// off while the mouse moves. Fast even sweeps work, resting on one spot does nothing, and
    /// going too deep anywhere snaps the blank.
    ///
    /// The rules live in LatheJob. This only turns mouse travel into cuts.
    /// </summary>
    public sealed class Lathe : MonoBehaviour, IInteractable
    {
        /// <summary>How far one unit of mouse travel moves the chisel along the blank.</summary>
        public float CursorSpeed = 0.028f;
        /// <summary>How much wood one unit of mouse travel takes off.</summary>
        public float Removal = 0.021f;

        /// <summary>Where a cancelled blank is put down. Set when the world is built.</summary>
        public Transform OutputPoint;

        public static Lathe Active { get; private set; }
        public static string Verdict { get; private set; }
        public static float VerdictTime { get; private set; }

        public LatheJob Job { get; private set; }
        public float Cursor { get; private set; }
        public string WoodId { get; private set; }

        public string Prompt(PlayerActor actor)
        {
            if (Active == this) return null;
            if (Holding(actor)) return "[E] drechseln";
            return "Drechselbank, braucht einen Rohling";
        }

        public bool CanInteract(PlayerActor actor) => Active == null && Holding(actor);

        public void Interact(PlayerActor actor) => Begin(actor);

        static bool Holding(PlayerActor actor) =>
            actor != null && actor.Carry.IsCarrying && actor.Carry.Held.Key.ItemId == "blank";

        public void Begin(PlayerActor actor)
        {
            if (!Holding(actor)) return;

            WoodId = actor.Carry.Held.Key.WoodId;
            actor.Carry.Consume();

            Job = new LatheJob();
            Cursor = 0.5f;
            Active = this;
            InputGate.Mode = InputGate.State.Minigame;
        }

        void Update()
        {
            if (Active != this || Job == null) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Stop();
                ItemFactory.SpawnOnGround(new ItemKey("blank", WoodId), Drop(), transform.parent);
                Say("Abgebrochen, der Rohling liegt daneben");
                return;
            }

            float travel = Mathf.Abs(Input.GetAxisRaw("Mouse X"));
            Cursor = Mathf.Clamp(Cursor + Input.GetAxisRaw("Mouse X") * CursorSpeed,
                                 -Job.Overrun, 1f + Job.Overrun);

            if (travel > 0.0001f)
                Job.Cut(Cursor, travel * Removal * Sharpness() / Hardness());

            if (Job.Broken || Job.Done) Finish();
        }

        Vector3 Drop() => OutputPoint != null
            ? OutputPoint.position
            : transform.position + transform.forward * 0.9f + Vector3.up * 0.6f;

        float Hardness()
        {
            var runtime = GameRuntime.Instance;
            var wood = runtime != null ? runtime.Content.Wood(WoodId) : null;
            return wood != null ? Mathf.Max(wood.Hardness, 0.2f) : 1f;
        }

        float Sharpness()
        {
            var runtime = GameRuntime.Instance;
            return runtime != null ? runtime.Company.Multiplier("lathe_speed", runtime.Content) : 1f;
        }

        void Finish()
        {
            var runtime = GameRuntime.Instance;
            Quality quality = Job.Result;
            Stop();

            if (runtime == null) return;

            var recipe = runtime.Content.Recipe("lathe_dowel");
            if (recipe == null) return;

            for (int o = 0; o < recipe.Output.Count; o++)
            {
                var amount = recipe.Output[o];
                var item = runtime.Content.Item(amount.Item);
                var key = new ItemKey(amount.Item, item != null && item.HasWood ? WoodId : null);
                if (o == 0) key = key.With(quality);
                runtime.Company.Store.Add(key, amount.Count);
            }

            if (quality == Quality.Scrap)
            {
                Say("Gebrochen, daraus wird nichts mehr");
            }
            else
            {
                runtime.Company.DowelsMade++;
                Say(quality == Quality.Sanded ? "Sauber, der muss nicht mehr geschliffen werden" : "Dübel fertig");
            }
        }

        void Stop()
        {
            Job = null;
            Active = null;
            InputGate.Mode = InputGate.State.Play;
        }

        static void Say(string text)
        {
            Verdict = text;
            VerdictTime = Time.time;
            var runtime = GameRuntime.Instance;
            if (runtime != null) runtime.Note("[Drechselbank] " + text);
        }
    }
}
