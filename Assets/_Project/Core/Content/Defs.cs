using System.Collections.Generic;

namespace WoodWorkshop.Core.Content
{
    public enum ItemCategory { Raw, Intermediate, Product, Byproduct, Tool, Part }

    /// <summary>How much of a job the player still has to do themselves.</summary>
    public enum AutomationLevel { Hand = 0, Tool = 1, Jig = 2, SemiAuto = 3, FullAuto = 4 }

    /// <summary>None is for things that have no grade, like a log or a bag of sawdust.</summary>
    public enum Quality { None = 0, Scrap = 1, Raw = 2, Sanded = 3, Fluted = 4, Waxed = 5 }

    public static class ItemTools
    {
        /// <summary>The effect a held or carried tool lends to the work.</summary>
        public static float Bonus(ItemDef def, string effect) =>
            def != null && def.Tool == effect ? def.ToolValue : 1f;
    }

    public sealed class WoodDef
    {
        public string Id;
        public string Name;
        /// <summary>1.0 is spruce. Drives cutting speed, tool wear and value.</summary>
        public float Hardness = 1f;
        public float ValueFactor = 1f;
        /// <summary>Act in which this wood becomes available.</summary>
        public int Tier = 1;
        public string ColorHex = "#C8A268";
        /// <summary>Prefix used in item names, for example "Buchen" in "Buchenstamm".</summary>
        public string NamePrefix;
        /// <summary>
        /// Game seconds from a felled stump to a full grown tree. Hard wood takes longer, so
        /// clearing the good stuff first costs you later.
        /// </summary>
        public float RegrowSeconds = 180f;
    }

    public sealed class ItemDef
    {
        public string Id;
        public string Name;
        public ItemCategory Category = ItemCategory.Intermediate;
        public int StackSize = 1;
        /// <summary>Carried on the shoulder: slows the player down, blocks jumping.</summary>
        public bool Heavy;
        /// <summary>What one piece costs in carrying capacity.</summary>
        public float Weight = 1f;
        /// <summary>Price in cents before wood and quality factors.</summary>
        public long BaseValueCents;
        /// <summary>True when the item keeps the wood it was made from.</summary>
        public bool HasWood = true;

        /// <summary>
        /// The effect this item lends while you carry it, for example fell_speed. A tool that
        /// lies in the store does nothing, which is the whole point of making it an item.
        /// </summary>
        public string Tool;
        public float ToolValue = 1f;
        /// <summary>
        /// True for a tool you swing, which has to be the slot in your hand. False for a tool
        /// you work with at a station, where the hand slot holds the workpiece.
        /// </summary>
        public bool ToolInHand;
        public bool IsTool => !string.IsNullOrEmpty(Tool);
    }

    public sealed class ItemAmount
    {
        public string Item;
        public int Count = 1;
    }

    public sealed class RecipeDef
    {
        public string Id;
        public string Station;
        public List<ItemAmount> Input = new List<ItemAmount>();
        public List<ItemAmount> Output = new List<ItemAmount>();
        public float Seconds = 1f;
        /// <summary>Lowest automation level that can run this recipe.</summary>
        public AutomationLevel MinLevel = AutomationLevel.Hand;
    }

    public sealed class MachineDef
    {
        public string Id;
        public string Name;
        public int Stage = 1;
        public AutomationLevel Level = AutomationLevel.Tool;
        public long PriceCents;
        public float PowerKw;
        public float FootprintX = 1f;
        public float FootprintZ = 1f;
        public List<string> Recipes = new List<string>();

        /// <summary>Fächer für das, was hineingelegt und herausgenommen wird.</summary>
        public int InputSlots = 4;
        public int OutputSlots = 4;

        /// <summary>
        /// Laufstunden bis zur Wartung. Null heißt, die Maschine verschleißt nicht, und das
        /// gilt für alles, was von Hand bedient wird.
        /// </summary>
        public float ServiceHours;
    }

    public sealed class UpgradeDef
    {
        public string Id;
        public string Name;
        /// <summary>
        /// The item this purchase hands over, if any. A thing you carry can be put down, given
        /// away or lost, and then the catalogue sells it again. Without an item the purchase is
        /// permanent, which only fits what belongs to the workshop itself.
        /// </summary>
        public string Item;
        public bool IsItem => !string.IsNullOrEmpty(Item);
        /// <summary>
        /// "tool" is a thing somebody holds, a sharper axe or a better saw. "crew" is training
        /// that counts for everyone in the lobby at once. Both are bought from the same board,
        /// but they are not the same kind of thing and the catalogue says so.
        /// </summary>
        public string Kind = "tool";
        public bool IsCrew => Kind == "crew";
        /// <summary>One short line for the catalogue.</summary>
        public string Note;
        public long PriceCents;
        public string Effect;
        public float Value;
        public List<string> Requires = new List<string>();
    }
}
