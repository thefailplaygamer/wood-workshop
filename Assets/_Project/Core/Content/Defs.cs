using System.Collections.Generic;

namespace WoodWorkshop.Core.Content
{
    public enum ItemCategory { Raw, Intermediate, Product, Byproduct, Tool, Part }

    /// <summary>How much of a job the player still has to do themselves.</summary>
    public enum AutomationLevel { Hand = 0, Tool = 1, Jig = 2, SemiAuto = 3, FullAuto = 4 }

    /// <summary>
    /// None is the plain thing: a log, a bag of sawdust, and a dowel nobody has worked on since
    /// it was turned, by hand or by machine. Two was a second word for the same dowel and is
    /// gone since save version 27. The number stays empty, old saves are full of it.
    /// </summary>
    public enum Quality { None = 0, Scrap = 1, Sanded = 3, Fluted = 4, Waxed = 5 }

    public static class ItemTools
    {
        /// <summary>The effect a held or carried tool lends to the work.</summary>
        public static float Bonus(ItemDef def, string effect) =>
            def != null && def.Tool == effect ? def.ToolValue : 1f;
    }

    /// <summary>
    /// One dowel size: a diameter and a length in millimetres. The size is part of the item id,
    /// so a works that makes four sizes has four products, four stock piles and four prices.
    /// What a size is worth stands in items.json like every other price. What stands here is
    /// what the size does to the machine that turns it.
    /// </summary>
    public sealed class SizeDef
    {
        public string Id;
        public string Name;

        /// <summary>The name in the language that is on.</summary>
        public string Display => Lang.Of("size." + Id, Name);

        public int Diameter;
        public int Length;

        /// <summary>How long a cycle takes against the eight by forty, which is one.</summary>
        public float Seconds = 1f;

        /// <summary>Pieces of waste the cut leaves. A thin dowel leaves more of the blank behind.</summary>
        public int Dust = 1;

        /// <summary>
        /// How many blanks go into one cut and how many dowels come out of it, against one and
        /// one for the eight by forty. A thick long dowel eats several blanks, and out of one
        /// blank come two of the thin short ones.
        /// </summary>
        public int Take = 1;
        public int Give = 1;

        /// <summary>
        /// The lowest kind of machine that turns this size. A hand lathe does the thin ones,
        /// the thick ones need a bank with a drive behind it.
        /// </summary>
        public AutomationLevel MinLevel = AutomationLevel.Hand;
    }

    /// <summary>
    /// One kind of sign somebody can leave in the room: the word on it, the colour of its head
    /// and how long it stands before it goes away by itself.
    /// </summary>
    public sealed class MarkDef
    {
        public string Id;
        public string Name;

        /// <summary>Six hex digits, the colour of the head. The world reads them.</summary>
        public string Colour = "ffffff";

        /// <summary>How long it stands. Minutes, because that is how long a job takes.</summary>
        public float Minutes = 5f;

        public string Display => Lang.Of("mark." + Id, Name);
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

        /// <summary>The name in the language that is on.</summary>
        public string Display => Lang.Of("wood." + Id, Name);

        /// <summary>
        /// What goes in front of an item name. German glues it on, English puts a space in
        /// between, and which of the two happens is a word in the table and not a rule here.
        /// </summary>
        public string Prefix => Lang.Of("wood." + Id + ".prefix",
                                        string.IsNullOrEmpty(NamePrefix) ? Name : NamePrefix);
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

        /// <summary>The name in the language that is on.</summary>
        public string Display => Lang.Of("item." + Id, Name);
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
        /// The family this item belongs to, for example dowel or bundle. Everything in a family
        /// is the same thing in another size, and a machine set to a size makes the item of its
        /// family that carries that size.
        /// </summary>
        public string Family;

        /// <summary>The size out of sizes.json, for an item that has one.</summary>
        public string Size;

        /// <summary>
        /// The effect this item lends while you carry it, for example fell_speed. A tool that
        /// lies in the store does nothing, which is the whole point of making it an item.
        /// </summary>
        /// <summary>
        /// True for what the extraction pulls out of a machine: sawdust, not slab offcuts.
        /// Offcuts are pieces of wood and belong in the box with everything else.
        /// </summary>
        public bool Extracted;

        public string Tool;
        public float ToolValue = 1f;

        /// <summary>
        /// How much edge one piece of work takes off, times the hardness of the wood. Zero
        /// means this tool never goes blunt, which is right for a hand cart and wrong for an
        /// axe.
        /// </summary>
        public float BluntPerUse;
        /// <summary>
        /// True for a tool you swing, which has to be the slot in your hand. False for a tool
        /// you work with at a station, where the hand slot holds the workpiece.
        /// </summary>
        public bool ToolInHand;
        public bool IsTool => !string.IsNullOrEmpty(Tool);
    }

    /// <summary>
    /// A kind of hired hand: what it costs to take on, what it costs by the hour, and how often
    /// it drops something. A cheap hand is cheap for a reason.
    /// </summary>
    public sealed class CrewDef
    {
        public string Id;
        public string Name;

        /// <summary>The name in the language that is on.</summary>
        public string Display => Lang.Of("hand." + Id, Name);

        /// <summary>One short line for the board.</summary>
        public string Note;

        public string Says => Lang.Of("hand." + Id + ".note", Note);

        public long HirePriceCents;
        public long WageCentsPerHour;

        /// <summary>The share of pieces this one spoils, from zero to one.</summary>
        public float Mistake;

        /// <summary>How fast this one walks, in metres a second.</summary>
        public float WalkSpeed = 1.3f;

        /// <summary>How many pieces this one carries in one go.</summary>
        public int CarryPieces = 20;

        /// <summary>Not for hire before the firm has this much reputation.</summary>
        public int MinReputation;
    }

    /// <summary>
    /// A kind of order the board can put up. The numbers are a frame, not a fixed order: the
    /// board draws the wood and the exact count inside it.
    /// </summary>
    public sealed class OrderDef
    {
        /// <summary>
        /// Whether the board may ask for this in any size it knows the firm could turn. An
        /// order for a size nobody can make yet is not an offer, it is a joke.
        /// </summary>
        public bool AnySize;

        public string Id;
        public string Name;

        /// <summary>The name in the language that is on.</summary>
        public string Display => Lang.Of("order." + Id, Name);

        public string Item;

        /// <summary>The grade asked for, written out. Left out means the plain thing.</summary>
        public string Grade;

        public Quality Quality
        {
            get
            {
                switch (Grade)
                {
                    case "Scrap": return Content.Quality.Scrap;
                    case "Sanded": return Content.Quality.Sanded;
                    case "Fluted": return Content.Quality.Fluted;
                    case "Waxed": return Content.Quality.Waxed;
                    default: return Content.Quality.None;
                }
            }
        }

        /// <summary>The smallest order of this kind, and how much more it can ask for.</summary>
        public int Count = 50;
        public int Spread = 50;

        /// <summary>Hours of game time until it is due.</summary>
        public float Hours = 6f;

        /// <summary>What it pays, as a factor on what the goods are worth at the stand.</summary>
        public float PayFactor = 1.3f;

        /// <summary>Reputation for delivering, and the same number lost for missing it.</summary>
        public int Reputation = 1;

        /// <summary>Not offered before the firm has this much reputation.</summary>
        public int MinReputation;
    }

    /// <summary>
    /// A piece of forest. Rings around the yard, from the nearest to the farthest, each with
    /// its own woods and its own right. Without the right the trees stand there and stay
    /// standing: somebody else owns them.
    /// </summary>
    public sealed class SectorDef
    {
        public string Id;
        public string Name;

        /// <summary>The name in the language that is on.</summary>
        public string Display => Lang.Of("sector." + Id, Name);

        /// <summary>Metres from the middle of the yard, inner edge and outer edge.</summary>
        public float Inner;
        public float Outer;

        /// <summary>How many trees stand here, over all the patches together.</summary>
        public int Trees = 10;

        /// <summary>Into how many patches this band is broken.</summary>
        public int Patches = 2;

        /// <summary>The woods that grow here, drawn one after another.</summary>
        public List<string> Woods = new List<string>();

        /// <summary>
        /// The purchase that makes this forest yours. Empty means it always was, and that is
        /// true for exactly one sector: the one behind the hall.
        /// </summary>
        public string Right;
    }

    public sealed class ItemAmount
    {
        public string Item;
        public int Count = 1;

        /// <summary>
        /// The grade this part has, written out: "Sanded", "Fluted", "Waxed", "Scrap". Left out
        /// it means the plain thing, which is what a billet or a blank always is.
        ///
        /// Two words mean something else. On the way in, "Any" takes whatever grade lies there
        /// and the machine remembers it for the rest of the cycle. On the way out, "Keep" gives
        /// back that same grade, which is how a bundle of waxed dowels stays waxed without a
        /// recipe for every grade.
        /// </summary>
        public string Grade;

        /// <summary>
        /// Marks the output that is waste: its count comes from the size being turned, not from
        /// the line above. A thin dowel leaves more sawdust than a thick one out of the same
        /// blank, and that is the only place where a size changes what a recipe gives.
        /// </summary>
        public bool Waste;

        public bool TakesAnyGrade => Grade == "Any";
        public bool KeepsGrade => Grade == "Keep";

        /// <summary>Whether a piece of this grade may go in here.</summary>
        public bool Fits(Quality grade) => TakesAnyGrade || grade == Quality;

        /// <summary>The written grade as a number. Any and Keep are not grades, so both are None.</summary>
        public Quality Quality
        {
            get
            {
                if (string.IsNullOrEmpty(Grade) || TakesAnyGrade || KeepsGrade) return Quality.None;

                switch (Grade)
                {
                    case "Scrap": return Quality.Scrap;
                    case "Sanded": return Quality.Sanded;
                    case "Fluted": return Quality.Fluted;
                    case "Waxed": return Quality.Waxed;
                    default: return Quality.None;
                }
            }
        }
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

        /// <summary>The name in the language that is on.</summary>
        public string Display => Lang.Of("machine." + Id, Name);
        public int Stage = 1;

        /// <summary>Which page of the build menu it stands on: saw, turn, finish or pack.</summary>
        public string Shelf = "saw";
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
        /// <summary>
        /// Seconds of setup when the machine has to be changed over: another recipe, another
        /// wood, another grade. Zero means it never needs it, which is right for a saw and
        /// wrong for a fluting press.
        /// </summary>
        public float SetupSeconds;

        public float ServiceHours;

        /// <summary>One short line for the build menu: what this machine does.</summary>
        public string Note;

        /// <summary>The note in the language that is on.</summary>
        public string Says => Lang.Of("machine." + Id + ".note", Note);
    }

    /// <summary>
    /// Ein Abschnitt Transport: Rutsche, Kurbelband, Motorband. Alle drei sind dasselbe Stück
    /// Code mit anderen Zahlen, und genau daran hängt die Stufenleiter des Transports.
    /// </summary>
    /// <summary>
    /// What a section does where several lines meet. A plain one carries, the three others are
    /// the whole of logistics: one line into two, several into one, and the one that reads what
    /// rides past.
    /// </summary>
    public enum Junction
    {
        /// <summary>Carries. Hands over to whatever lies at its end.</summary>
        None = 0,
        /// <summary>Takes from several sections at once, into any free slot.</summary>
        Merge = 1,
        /// <summary>Hands over to the sections at its end in turn.</summary>
        Split = 2,
        /// <summary>Sends what matches straight on and everything else to the side.</summary>
        Sort = 3
    }

    public sealed class BeltDef
    {
        public string Id;
        public string Name;

        /// <summary>The name in the language that is on.</summary>
        public string Display => Lang.Of("belt." + Id, Name);
        public string Note = "";

        /// <summary>The note in the language that is on.</summary>
        public string Says => Lang.Of("belt." + Id + ".note", Note);
        public int Stage = 1;
        public AutomationLevel Level = AutomationLevel.Tool;
        public long PriceCents;

        /// <summary>Länge eines Abschnitts in Metern und wie viele Plätze darauf liegen.</summary>
        public float Length = 1.5f;
        public int Slots = 6;

        /// <summary>
        /// Tausendstel eines Platzes pro Takt. Ganze Zahl, damit nichts driftet: zweihundert
        /// heißt ein Platz in fünf Takten, also eine halbe Sekunde.
        /// </summary>
        public int SlotThousandths = 200;

        public float PowerKw;

        /// <summary>Läuft nur, wenn das Ende tiefer liegt als der Anfang.</summary>
        public bool NeedsSlope;

        /// <summary>Läuft nur, solange jemand daneben kurbelt.</summary>
        public bool NeedsCrank;

        /// <summary>
        /// Hebt, was es trägt, auf die Ebene darüber. Ein Aufzug nimmt unten an und gibt oben
        /// ab, sonst ist er ein Abschnitt wie jeder andere. Wie hoch das ist, weiß die Welt und
        /// nicht der Kern.
        /// </summary>
        public bool Lifts;

        /// <summary>What happens where lines meet. A plain section just carries.</summary>
        public Junction Junction = Junction.None;

        public float Width = 0.5f;
    }

    /// <summary>
    /// A roof on posts for the yard. Two sizes, both whole multiples of the half metre they
    /// snap to, so a row of them is one roof and not a row of roofs.
    /// </summary>
    public sealed class CanopyDef
    {
        public string Id;
        public string Name;

        /// <summary>The name in the language that is on.</summary>
        public string Display => Lang.Of("canopy." + Id, Name);

        public float SizeX = 3f;
        public float SizeZ = 3f;
        public long PriceCents;

        /// <summary>One short line for the build menu.</summary>
        public string Note;

        /// <summary>The note in the language that is on.</summary>
        public string Says => Lang.Of("canopy." + Id + ".note", Note);
    }

    /// <summary>
    /// A lamp the firm can put up where it works. The reach is what the floor gets, not what
    /// the bulb throws: a lamp that lights a wall is no use to anybody standing at a machine.
    /// </summary>
    /// <summary>
    /// One thing a workshop can have achieved. A number it has to reach and a name for having
    /// reached it. Nothing is locked behind one, and nothing is lost when the number falls
    /// again: an award says what happened once.
    /// </summary>
    public sealed class AwardDef
    {
        public string Id;
        public string Name;

        /// <summary>Which of the numbers in <see cref="Progress.Scores"/> this one watches.</summary>
        public string Need;

        /// <summary>How far that number has to get. Money in cents, time in ticks.</summary>
        public long Amount;

        /// <summary>One short line, shown under the name.</summary>
        public string Note;

        public string Display => Lang.Of("award." + Id, Name);
        public string Says => Lang.Of("award." + Id + ".note", Note);
    }

    public sealed class LampDef
    {
        public string Id;
        public string Name;

        /// <summary>How far from the post it is still bright enough to work, in metres.</summary>
        public float Reach = 4.5f;

        /// <summary>How high the shade hangs.</summary>
        public float Height = 2.3f;

        public long PriceCents;

        /// <summary>One short line for the build menu.</summary>
        public string Note;

        public string Display => Lang.Of("lamp." + Id, Name);
        public string Says => Lang.Of("lamp." + Id + ".note", Note);
    }

    /// <summary>
    /// What working in the dark costs. The daylight in the yard counts as light, a lamp under
    /// the ceiling lights what is near it, and the far corner of a big hall is where this
    /// starts to matter.
    /// </summary>
    /// <summary>
    /// What the trade pays and what it takes off. Every number here is a price or a bound on
    /// one, so none of them belongs in the code.
    /// </summary>
    public sealed class MarketDef
    {
        /// <summary>The numbers as they stand without a file, for tests and tools.</summary>
        public static readonly MarketDef Plain = new MarketDef();

        public string Id = "market";

        /// <summary>
        /// How many pieces of one kind it takes to push its price down by half. Counted across
        /// rounds, so dumping everything at once is the expensive way to sell.
        /// </summary>
        public int GlutPieces = 6000;

        /// <summary>What the trade will not go below, however much it is offered.</summary>
        public float Floor = 0.35f;

        /// <summary>How far prices move on their own, down and up.</summary>
        public float Low = 0.82f;
        public float High = 1.24f;

        /// <summary>What the ramp pays, against what the same piece fetches at the counter.</summary>
        public float RampCut = 0.86f;

        /// <summary>
        /// What the yard adds to the worth of the logs it drives over. Buying wood is
        /// convenience, so whoever walks into the forest should always be better off.
        /// </summary>
        public float DeliveryMarkup = 1.8f;

        /// <summary>How many logs one delivery brings.</summary>
        public int LogsPerDelivery = 5;

        /// <summary>What a grade does to the price. Plain is one and stands nowhere.</summary>
        public float Scrap = 0.30f;
        public float Sanded = 1.35f;
        public float Fluted = 1.70f;
        public float Waxed = 2.10f;
    }

    public sealed class DarkDef
    {
        public string Id = "dark";

        /// <summary>
        /// How far a lamp lights the floor around it, in metres. A bulb under a three metre
        /// ceiling throws further than this, but not far enough to work by.
        /// </summary>
        public float Reach = 4.5f;

        /// <summary>What a dark workstation does to the pieces a hand spoils on the way in.</summary>
        public float Mistake = 2f;

        /// <summary>How fast hand work goes in the dark, as a share of what it is in the light.</summary>
        public float Pace = 0.9f;
    }

    /// <summary>
    /// A ready made figure for the editor. Nine numbers in one line, the same line the look
    /// travels in, so a template is content and not a case in a switch.
    /// </summary>
    public sealed class LookDef
    {
        public string Id;
        public string Name;

        /// <summary>The packed look. Clothes nobody earned are dropped when it is put on.</summary>
        public string Line = "";

        public string Display => Lang.Of("preset." + Id, Name);
    }

    /// <summary>
    /// What standing in the open costs a machine. A saw puts up with it, a wax bath does not,
    /// and a roof takes all of it away again.
    /// </summary>
    public sealed class OutsideDef
    {
        public string Id = "open";

        /// <summary>How fast it still runs out there, as a share of what it does inside.</summary>
        public float Pace = 0.75f;

        /// <summary>How much faster it wears.</summary>
        public float Wear = 2f;

        /// <summary>The finest grade it can still turn out. Anything above it waits for a roof.</summary>
        public Quality TopGrade = Quality.Sanded;
    }

    /// <summary>
    /// One of the three lines a single machine can be upgraded along. The numbers live here and
    /// not in the code, so what a step is worth can be tuned without a build.
    ///
    /// PerStep means something different in each line, because the lines do different things:
    /// a share of speed for the drive, a share of the changeover and of the spoiling for the
    /// guide, and whole slots for the storage. Whoever reads the line knows which it is.
    /// </summary>
    public sealed class MachineLineDef
    {
        public string Id;
        public string Name;

        /// <summary>The name in the language that is on.</summary>
        public string Display => Lang.Of("line." + Id, Name);

        /// <summary>How many steps there are above nought.</summary>
        public int Steps = 3;

        /// <summary>What one step is worth.</summary>
        public float PerStep;

        /// <summary>What the first step costs, as a share of what the machine itself cost.</summary>
        public float PriceShare = 0.2f;

        /// <summary>How much dearer every step is than the one before it.</summary>
        public float PriceRise = 1.7f;

        /// <summary>One short line for the machine window.</summary>
        public string Note;

        /// <summary>The note in the language that is on.</summary>
        public string Says => Lang.Of("line." + Id + ".note", Note);
    }

    public sealed class UpgradeDef
    {
        public string Id;
        public string Name;

        /// <summary>The name in the language that is on.</summary>
        public string Display => Lang.Of("upgrade." + Id, Name);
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

        /// <summary>
        /// "perk" is what the trade grants a name it knows: paid for in money like everything
        /// else, but on the board only once the reputation is there.
        /// </summary>
        public bool IsPerk => Kind == "perk";

        /// <summary>Which page of the catalogue it stands on.</summary>
        public string Shelf = "works";

        /// <summary>Not on the board before the firm has this much reputation.</summary>
        public int MinReputation;
        /// <summary>One short line for the catalogue.</summary>
        public string Note;

        /// <summary>The note in the language that is on.</summary>
        public string Says => Lang.Of("upgrade." + Id + ".note", Note);
        public long PriceCents;
        public string Effect;
        public float Value;
        public List<string> Requires = new List<string>();
    }

    /// <summary>
    /// One act of the workshop: the chapter the firm is in and what it takes to leave it.
    /// Which goals those are belongs in acts.json, not in code.
    /// </summary>
    public sealed class ActDef
    {
        public string Id;
        public string Name;

        /// <summary>The name in the language that is on.</summary>
        public string Display => Lang.Of("act." + Id, Name);
        public List<GoalDef> Goals = new List<GoalDef>();
    }

    /// <summary>
    /// One line on the board. Kind says what is counted, Value names the thing where the kind
    /// needs one, and Need is how much of it there has to be.
    /// </summary>
    public sealed class GoalDef
    {
        public string Id;
        public string Kind;
        public string Value;
        public int Need = 1;

        /// <summary>Which act this belongs to. Filled in when the file is read.</summary>
        public string ActId;

        /// <summary>The line in the language that is on. It stands in the table, not here.</summary>
        public string Display => Lang.T("goal." + ActId + "." + Id);
    }
}
