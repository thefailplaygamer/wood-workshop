namespace WoodWorkshop.Core
{
    /// <summary>
    /// The first hour. Not a cage: one line at a time saying what there is to do next, and it
    /// moves on by itself as soon as the workshop shows the step happened. Nothing is blocked,
    /// nothing has to be clicked away, and whoever knows the game can switch it off.
    ///
    /// It sits in the company, because what has already been done is a fact about the workshop
    /// and not about the person at the keyboard.
    /// </summary>
    public sealed class FirstDay
    {
        /// <summary>In order. Each one is a thing that leaves a mark somewhere.</summary>
        public enum Step
        {
            Fell = 0,
            Saw = 1,
            Blank = 2,
            Dowel = 3,
            Sell = 4,
            Axe = 5,
            Machine = 6,
            Belt = 7,
            Done = 8
        }

        public Step Now = Step.Fell;

        /// <summary>Switched off by hand. Never comes back on its own.</summary>
        public bool Off;

        /// <summary>Nothing left to say.</summary>
        public bool Silent => Off || Now == Step.Done;

        /// <summary>The key of the line to show, or null when there is nothing to say.</summary>
        public string Line => Silent ? null : "first." + Now.ToString().ToLowerInvariant();

        /// <summary>How far along, for a row of dots.</summary>
        public int Reached => (int)Now;
        public static int Steps => (int)Step.Done;

        public void Skip()
        {
            Off = true;
        }

        /// <summary>
        /// Looks at the workshop and moves on if the step has happened. Runs every tick, so it
        /// has to be cheap and must never change anything but itself.
        /// </summary>
        public void Watch(CompanyState company)
        {
            if (company == null || Silent) return;

            // More than one step can fall at once: somebody who already knows the game has
            // sold dowels before the guide ever mentions the lathe.
            for (int guard = 0; guard < Steps && !Silent; guard++)
            {
                if (!Reached_(company, Now)) return;

                Now = (Step)((int)Now + 1);
            }
        }

        static bool Reached_(CompanyState company, Step step)
        {
            switch (step)
            {
                case Step.Fell: return company.TreesFelled >= 1 || Dowelled(company);
                case Step.Saw: return Has(company, "billet") || Has(company, "blank") || Dowelled(company);
                case Step.Blank: return Has(company, "blank") || Dowelled(company);
                case Step.Dowel: return Dowelled(company);
                case Step.Sell: return company.DowelsSold >= 1;
                case Step.Axe: return Owns(company, "axe") || Owns(company, "chainsaw");
                case Step.Machine: return company.Factory.Count >= 1;
                case Step.Belt: return company.Conveyors.Count >= 1;
                default: return true;
            }
        }

        /// <summary>A dowel that exists says that everything before it happened.</summary>
        static bool Dowelled(CompanyState company) => company.DowelsMade >= 1;

        /// <summary>Anybody in the workshop counts. Two people share one first day.</summary>
        static bool Owns(CompanyState company, string itemId)
        {
            var crew = company.Crew.Members;

            for (int i = 0; i < crew.Count; i++)
                if (company.Owns(itemId, crew[i])) return true;

            return false;
        }

        /// <summary>
        /// One of these anywhere the company can see: in the box, in a tray or in somebody's
        /// pack. By item and not by key, because a billet always carries a wood with it.
        /// </summary>
        static bool Has(CompanyState company, string itemId)
        {
            if (Holds(company.Store, itemId) || Holds(company.Pile, itemId)) return true;

            foreach (var pair in company.Trays)
                if (Holds(pair.Value, itemId)) return true;

            var crew = company.Crew.Members;
            for (int i = 0; i < crew.Count; i++)
                if (Holds(crew[i].Pack.Items, itemId)) return true;

            return false;
        }

        static bool Holds(Inventory where, string itemId)
        {
            if (where == null) return false;

            for (int i = 0; i < where.SlotCount; i++)
            {
                var slot = where.Slot(i);
                if (!slot.IsEmpty && slot.Key.ItemId == itemId) return true;
            }

            return false;
        }
    }
}
