using System.Collections.Generic;

namespace WoodWorkshop.Core.Saves
{
    public sealed class SavedStack
    {
        public string Item;
        public string Wood;
        public int Quality;
        public int Count;
    }

    /// <summary>
    /// One member of the workshop crew. The key is the Steam id, or a locally generated key when
    /// somebody joined over address and port. Unknown key means a fresh character.
    /// </summary>
    public sealed class SavedCrewMember
    {
        public string PlayerKey;
        public string Name;
        public string Appearance;
        public long TicksWorked;

        /// <summary>Added in version 4: everybody carries their own.</summary>
        public List<SavedStack> Backpack = new List<SavedStack>();
        public int SelectedSlot;
    }

    /// <summary>
    /// A machine as it stands in the hall, with what is in it and how far the running cycle
    /// got. Position and not a grid cell, because the workshop has no grid.
    /// </summary>
    public sealed class SavedMachine
    {
        public string Kind;
        public float X;
        public float Z;

        /// <summary>Ground or mezzanine. Nothing else is a floor.</summary>
        public int Level;

        public float Yaw;

        public string Recipe;
        public string Wood;

        /// <summary>The grade of the running cycle, for a recipe that passes one through.</summary>
        public int Grade;

        /// <summary>Ticks left of a setup, and what the machine stands set up for.</summary>
        public long Setup;
        public string SetRecipe;
        public string SetWood;
        public int SetGrade;

        /// <summary>The dowel size it is changed over to, and the one it stands set up for. Version 24.</summary>
        public string SizeId;
        public string SetSize;
        public long Progress;
        public long Needed;
        public long TicksRun;

        /// <summary>
        /// The three upgrade lines, nought to three steps each. Version 20. They belong to this
        /// machine and nowhere else, so moving it takes them along and selling it loses them.
        /// </summary>
        public int Drive;
        public int Guide;
        public int Store;

        public List<SavedStack> Input = new List<SavedStack>();
        public List<SavedStack> Output = new List<SavedStack>();
    }

    /// <summary>One parcel on a belt, on its whole slot.</summary>
    public sealed class SavedRide
    {
        public string Item;
        public string Wood;
        public int Quality;
        public int Count;
        public int Slot;
    }

    /// <summary>
    /// One section of transport, where it lies and what is on it. Height is in there, because a
    /// chute that loads back flat would stop working.
    /// </summary>
    public sealed class SavedBelt
    {
        public string Kind;
        public float X;
        public float Z;

        /// <summary>Ground or mezzanine, the same as a machine has.</summary>
        public int Level;

        public float Yaw;
        public float Height;
        public int Carry;

        /// <summary>Which output a switch used last.</summary>
        public int Turn;

        /// <summary>What a sorter sends straight on. Empty means nothing is set.</summary>
        public string Wanted = "";

        /// <summary>Whether the section helps itself to the store it starts at.</summary>
        public bool Tap;

        public List<SavedRide> Load = new List<SavedRide>();
    }

    /// <summary>How sharp one kind of tool is. One line per kind that was ever used.</summary>
    /// <summary>A roof on posts out in the yard. Version 20.</summary>
    public sealed class SavedCanopy
    {
        public string Kind;
        public float X;
        public float Z;
        public float Yaw;
    }

    /// <summary>A lamp standing where somebody works. Version 21.</summary>
    /// <summary>One award and the tick the workshop earned it on.</summary>
    public sealed class SavedAward
    {
        public string Id;
        public long Tick;
    }

    public sealed class SavedLamp
    {
        public string Kind;
        public float X;
        public float Z;
    }

    public sealed class SavedEdge
    {
        public string Item;
        public float Edge = 1f;
    }

    /// <summary>One order, written out, so it stays what it was when it was offered.</summary>
    public sealed class SavedOrder
    {
        public string Id;
        public string Item;
        public string Wood;
        public int Grade;
        public int Count;
        public long PayCents;
        public int Reputation;
        public long Offered;
        public long Due;
        public bool Taken;
    }

    /// <summary>One hired hand.</summary>
    public sealed class SavedHand
    {
        public string Id;
        public string Kind;
        public string Name;
        public int Post = -1;
        public int Handled;
        public int Spoiled;
        public double Slip;
        public long SinceWage;

        public float X;
        public float Z;

        /// <summary>Which floor they were standing on, so nobody loads in mid air.</summary>
        public int Level;

        /// <summary>What is in their arms, which belongs to the firm and may not vanish.</summary>
        public string Item;
        public string Wood;
        public int Grade;
        public int Carried;
    }

    /// <summary>One pile the trade has had enough of.</summary>
    public sealed class SavedGlut
    {
        public string Item;
        public int Pieces;
    }

    /// <summary>One collection point out in the wood, with what lies on it.</summary>
    public sealed class SavedLanding
    {
        public string Stand;
        public bool Harvester;
        public int Ticks;
        public List<SavedStack> Store = new List<SavedStack>();
    }

    /// <summary>One thing lying on the floor.</summary>
    public sealed class SavedLoose
    {
        public string Item;
        public string Wood;
        public int Quality;
        public int Count = 1;
        public float X;
        public float Y;
        public float Z;
        public float Pitch;
        public float Yaw;
        public float Roll;
    }

    /// <summary>What a hand station still holds.</summary>
    public sealed class SavedTray
    {
        public string Station;
        public List<SavedStack> Items = new List<SavedStack>();
    }

    /// <summary>A tree that is down.</summary>
    public sealed class SavedStump
    {
        public string Tree;
        public long Since;
        public long Takes;
    }

    public sealed class SaveData
    {
        /// <summary>What lies about, what is in the trays and which trees are down.</summary>
        public List<SavedLoose> Ground = new List<SavedLoose>();
        public List<SavedTray> Trays = new List<SavedTray>();
        public List<SavedStump> Stumps = new List<SavedStump>();

        /// <summary>All the money that ever came in and went out, and the orders that went out.</summary>
        public long EarnedCents;
        public long SpentCents;
        public int OrdersDone;

        public int SchemaVersion = SaveSystem.CurrentSchemaVersion;

        /// <summary>How far the first day got, and whether it was switched off. Version 18.</summary>
        public int GuideStep;
        public bool GuideOff;
        public string CompanyName = "Holzwerkstatt";
        public long MoneyCents;
        public long Tick;
        public bool Cheated;

        /// <summary>
        /// When this was written, in seconds since 1970 in UTC. The shift that runs while
        /// nobody plays is measured against it, and a save without one gets no shift.
        /// </summary>
        public long WrittenAt;

        public long DowelsMade;
        public long HandMade;
        public long DowelsSold;
        public long TreesFelled;
        public long Accidents;

        /// <summary>What the workshop has achieved, each with the tick it happened on.</summary>
        public List<SavedAward> Awards = new List<SavedAward>();

        public List<string> UnlockedUpgrades = new List<string>();
        public List<string> UnlockedWoods = new List<string>();
        public List<SavedStack> Store = new List<SavedStack>();

        /// <summary>The logs on the frame in the yard, since schema 26 a store of its own.</summary>
        public List<SavedStack> Pile = new List<SavedStack>();
        public List<SavedMachine> Machines = new List<SavedMachine>();
        public List<SavedBelt> Belts = new List<SavedBelt>();
        public List<SavedEdge> Edges = new List<SavedEdge>();

        public int Reputation;
        public long LastOffer;
        public int OrdersWritten;
        public List<SavedOrder> Orders = new List<SavedOrder>();

        public List<SavedStack> Ramp = new List<SavedStack>();
        public long RampTicks;
        public int Shipped;
        public long ShippedCents;

        public long MarketRound;
        public List<SavedGlut> Market = new List<SavedGlut>();

        /// <summary>What stands in the yard as a roof. Version 20.</summary>
        public List<SavedCanopy> Canopies = new List<SavedCanopy>();

        /// <summary>What lamps have been put up in the works. Version 21.</summary>
        public List<SavedLamp> Lamps = new List<SavedLamp>();

        /// <summary>The number the wood is laid out from.</summary>
        public int WorldSeed = 1;

        public List<SavedLanding> Landings = new List<SavedLanding>();

        public int Unpaid;
        public int HandsHired;
        public List<SavedHand> Hands = new List<SavedHand>();
        public List<SavedCrewMember> Crew = new List<SavedCrewMember>();

        /// <summary>
        /// Version 2 put the pack here. Version 4 moved it onto the crew member and leaves this
        /// empty, because every save still has to read through the old steps.
        /// </summary>
        public List<SavedStack> Backpack = new List<SavedStack>();
        public List<SavedStack> Stand = new List<SavedStack>();
        public int SelectedSlot;
    }
}
