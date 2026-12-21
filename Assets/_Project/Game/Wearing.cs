using WoodWorkshop.Core;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// What the person standing at a station has on. The look lives on the crew member, so a
    /// guest's apron works in the host's workshop the same way the host's does, and a body with
    /// nobody behind it falls back on whoever sits at this computer.
    /// </summary>
    public static class Wearing
    {
        /// <summary>The packed look of this person, or an empty line for nobody.</summary>
        public static string Of(PlayerActor actor)
        {
            var member = actor != null && actor.Carry != null ? actor.Carry.Member : null;
            if (member != null) return member.Appearance ?? "";

            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return "";

            var me = runtime.Company.Crew.Me;
            return me != null ? me.Appearance ?? "" : "";
        }

        /// <summary>The factor one effect has on this person's work. One when nothing helps.</summary>
        public static float Factor(string effect, PlayerActor actor)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return 1f;

            return Core.Content.Workwear.Factor(runtime.Content, runtime.Company, Of(actor), effect);
        }
    }
}
