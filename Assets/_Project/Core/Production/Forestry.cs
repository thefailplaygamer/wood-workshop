using System.Collections.Generic;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Core.Production
{
    /// <summary>
    /// A collection point in one patch of wood. Logs go in, a belt or a pair of hands takes
    /// them out. With a harvester on it, the logs arrive by themselves.
    /// </summary>
    public sealed class Landing
    {
        /// <summary>Which patch of the laid out wood this stands in.</summary>
        public string StandId;

        /// <summary>What lies here. Small on purpose: the chain has to keep moving.</summary>
        public Inventory Store;

        /// <summary>Whether a harvester works this patch.</summary>
        public bool Harvester;

        /// <summary>Ticks the harvester has worked on the log it is cutting.</summary>
        public int Ticks;

        /// <summary>The log it last put down, for the window and for the wire.</summary>
        public string LastWood = "";
    }

    /// <summary>
    /// The way out of the wood. Three steps, and each one is worth money: carry it yourself,
    /// put a collection point in the patch and run a belt from it, and finally buy a harvester
    /// that fells without you.
    ///
    /// All of it is data and runs in the tick. Nothing here knows what a tree looks like.
    /// </summary>
    public sealed class Forestry
    {
        /// <summary>How many logs fit on a landing.</summary>
        public const int Slots = 6;

        /// <summary>The purchase that pays for one collection point.</summary>
        public const string LandingUpgrade = "forest_landing";

        /// <summary>The purchase that pays for one harvester.</summary>
        public const string HarvesterUpgrade = "forest_harvester";

        readonly List<Landing> _landings = new List<Landing>();

        public int Count => _landings.Count;

        public Landing At(int index) => index >= 0 && index < _landings.Count ? _landings[index] : null;

        public Landing Of(string standId)
        {
            if (string.IsNullOrEmpty(standId)) return null;

            for (int i = 0; i < _landings.Count; i++)
                if (_landings[i].StandId == standId) return _landings[i];

            return null;
        }

        /// <summary>Puts a landing into a patch. Returns the one that is already there.</summary>
        public Landing Add(string standId, ContentDatabase content)
        {
            var found = Of(standId);
            if (found != null) return found;

            var landing = new Landing
            {
                StandId = standId,
                Store = new Inventory(Slots, content)
            };

            _landings.Add(landing);
            return landing;
        }

        public void Clear() => _landings.Clear();

        /// <summary>
        /// What a harvester does in a tick: it works on one log at a time, and when the log is
        /// done it goes on the landing. A full landing stops it, which is the whole reason the
        /// belt matters.
        /// </summary>
        public void Step(CompanyState company, ContentDatabase content, int ticks)
        {
            if (ticks <= 0 || company == null || content == null) return;

            var forest = company.Forest;

            for (int i = 0; i < _landings.Count; i++)
            {
                var landing = _landings[i];
                if (!landing.Harvester) continue;

                var stand = forest.Of(landing.StandId);
                if (stand == null || stand.Woods.Count == 0) continue;

                // A right that was never bought, or was never needed, decides whether this
                // patch may be worked at all.
                if (!string.IsNullOrEmpty(stand.Right) && !company.IsUnlocked(stand.Right)) continue;

                int perLog = TicksPerLog(content);

                landing.Ticks += ticks;

                while (landing.Ticks >= perLog)
                {
                    landing.Ticks -= perLog;

                    // Which wood comes next is fixed by how many logs this landing has cut, so
                    // host and guest get the same log.
                    int turn = (int)company.TreesFelled + i;
                    string woodId = stand.Woods[turn % stand.Woods.Count];

                    var key = new ItemKey("log", woodId);

                    if (landing.Store.Add(key, 1) > 0)
                    {
                        // Nowhere to put it: the machine waits with a finished log in the jaws.
                        landing.Ticks = perLog;
                        break;
                    }

                    landing.LastWood = woodId;
                    company.TreesFelled++;
                }
            }
        }

        /// <summary>How long a harvester takes for one log, in ticks.</summary>
        public static int TicksPerLog(ContentDatabase content)
        {
            float seconds = 24f;

            var def = content != null ? content.Upgrade(HarvesterUpgrade) : null;
            if (def != null && def.Value > 0.1f) seconds = def.Value;

            int ticks = (int)(seconds * Simulation.SimClock.TicksPerSecond + 0.5f);
            return ticks < 1 ? 1 : ticks;
        }

        /// <summary>Everything lying in the wood, for the window and for a quick look.</summary>
        public int Waiting()
        {
            int sum = 0;

            for (int i = 0; i < _landings.Count; i++)
            {
                var store = _landings[i].Store;
                for (int s = 0; s < store.SlotCount; s++)
                    if (!store.Slot(s).IsEmpty) sum += store.Slot(s).Count;
            }

            return sum;
        }
    }
}
