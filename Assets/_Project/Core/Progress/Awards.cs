using System.Collections.Generic;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Core.Progress
{
    /// <summary>
    /// What the workshop has achieved, and when. An award is earned once and never lost, not
    /// even when the machines are sold again: it says what happened, not what is.
    ///
    /// It belongs to the firm and not to the person at the keyboard, like everything else in
    /// the save, so a workshop that four people built has one list and all four see it.
    /// </summary>
    public sealed class Awards
    {
        readonly Dictionary<string, long> _got = new Dictionary<string, long>();
        readonly List<string> _fresh = new List<string>();

        /// <summary>How many are earned.</summary>
        public int Count => _got.Count;

        public bool Has(string id) => id != null && _got.ContainsKey(id);

        /// <summary>The tick it was earned on, or minus one.</summary>
        public long When(string id)
        {
            long tick;
            return id != null && _got.TryGetValue(id, out tick) ? tick : -1L;
        }

        /// <summary>Every earned id, for the save and for the wire.</summary>
        public IEnumerable<KeyValuePair<string, long>> All => _got;

        /// <summary>
        /// How fresh an award from the host has to be to still be worth a line, in ticks. A
        /// guest who joins a workshop with twenty awards wants to read none of them.
        /// </summary>
        public const long Recent = 50;

        /// <summary>
        /// One that came over the wire. Just earned means it gets its line here too, so a guest
        /// reads the same news as the host. Long past means it happened before this computer
        /// was ever in the workshop, and then it only goes on the list.
        /// </summary>
        public void Arrive(string id, long tick, long now)
        {
            if (string.IsNullOrEmpty(id) || _got.ContainsKey(id)) return;

            _got[id] = tick;
            if (tick > now - Recent) _fresh.Add(id);
        }

        /// <summary>
        /// Puts one in without asking whether it was earned. The save and the host say so, and
        /// neither of them is going to be argued with.
        /// </summary>
        public void Adopt(string id, long tick)
        {
            if (string.IsNullOrEmpty(id)) return;

            _got[id] = tick;
        }

        public void Clear()
        {
            _got.Clear();
            _fresh.Clear();
        }

        /// <summary>The next one just earned, or null. Taken out, so it is said once.</summary>
        public string Take()
        {
            if (_fresh.Count == 0) return null;

            string id = _fresh[0];
            _fresh.RemoveAt(0);
            return id;
        }

        /// <summary>
        /// Hands out everything the workshop has already reached and says nothing about it. A
        /// save from before the awards existed has earned a dozen of them, and reading its whole
        /// life out one line at a time is no way to come back to work.
        /// </summary>
        public void Settle(CompanyState company, ContentDatabase content)
        {
            Watch(company, content);
            _fresh.Clear();
        }

        /// <summary>
        /// Looks at the workshop and hands out what has been reached. Runs once per batch of
        /// ticks, so it has to be cheap and must change nothing but itself.
        /// </summary>
        public void Watch(CompanyState company, ContentDatabase content)
        {
            if (company == null || content == null) return;

            var all = content.Awards;

            for (int i = 0; i < all.Count; i++)
            {
                var def = all[i];
                if (def == null || _got.ContainsKey(def.Id)) continue;
                if (Scores.Of(company, def.Need) < def.Amount) continue;

                _got[def.Id] = company.Clock.Tick;

                // More than one can fall in the same tick, and each one gets its line.
                _fresh.Add(def.Id);
            }
        }
    }
}
