using System.Collections.Generic;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Core.Simulation;

namespace WoodWorkshop.Core
{
    /// <summary>
    /// One hired hand. Stands at a machine, keeps it fed out of the box, puts what comes out
    /// back into the box, and costs wages whether the machine runs or not.
    ///
    /// A post is the index of a machine. Nobody wanders: walking across the hall comes with the
    /// pathfinding, and until then an apprentice is a pair of hands at one place.
    /// </summary>
    public sealed class Apprentice
    {
        public string Id;

        /// <summary>Which kind out of the content data: wage, speed, mistakes.</summary>
        public string Kind;

        public string Name;

        /// <summary>The machine this one stands at, or minus one for nobody's machine.</summary>
        public int Post = -1;

        /// <summary>Pieces handled and pieces spoiled, which is how the next mistake is due.</summary>
        public int Handled;
        public int Spoiled;

        /// <summary>Ticks since the last wage was paid.</summary>
        public long SinceWage;

        public bool Posted => Post >= 0;
    }

    /// <summary>
    /// Everyone the workshop pays. Hiring, posting, wages and mistakes, all of it here, because
    /// all of it decides numbers that end up in the save.
    /// </summary>
    public sealed class Workforce
    {
        readonly List<Apprentice> _hands = new List<Apprentice>();

        public IReadOnlyList<Apprentice> All => _hands;
        public int Count => _hands.Count;

        /// <summary>Counts up, so every hand gets a name of its own.</summary>
        public int Hired;

        public Apprentice Find(string id)
        {
            for (int i = 0; i < _hands.Count; i++)
                if (_hands[i].Id == id) return _hands[i];

            return null;
        }

        /// <summary>Who stands at this machine, if anybody.</summary>
        public Apprentice At(int machine)
        {
            for (int i = 0; i < _hands.Count; i++)
                if (_hands[i].Post == machine) return _hands[i];

            return null;
        }

        public void Adopt(Apprentice hand)
        {
            if (hand != null) _hands.Add(hand);
        }

        public void Clear() => _hands.Clear();

        /// <summary>Takes somebody on, against the hiring fee.</summary>
        public Apprentice Hire(CrewDef def, CompanyState company)
        {
            if (def == null || company == null) return null;
            if (!company.Wallet.TrySpend(new Money(def.HirePriceCents))) return null;

            Hired++;

            var hand = new Apprentice
            {
                Id = "hand" + Hired,
                Kind = def.Id,
                Name = def.Display + " " + Hired
            };

            _hands.Add(hand);
            return hand;
        }

        /// <summary>Lets somebody go. No notice, no severance, this is a small workshop.</summary>
        public bool Fire(string id)
        {
            var hand = Find(id);
            if (hand == null) return false;

            _hands.Remove(hand);
            return true;
        }

        /// <summary>
        /// Puts somebody at a machine, and takes whoever stood there off it: two people at one
        /// machine would be two pairs of hands for one job. A post below zero is no post.
        /// </summary>
        public bool Post(string id, int machine, CompanyState company)
        {
            var hand = Find(id);
            if (hand == null) return false;

            if (machine >= 0)
            {
                if (company == null || machine >= company.Factory.Count) return false;

                var there = At(machine);
                if (there != null && there != hand) there.Post = -1;
            }

            hand.Post = machine < 0 ? -1 : machine;
            return true;
        }

        /// <summary>
        /// One pass of hired work, in whole ticks like everything else, so the same run gives
        /// the same result.
        /// </summary>
        public void Step(CompanyState company, ContentDatabase content, int ticks)
        {
            if (company == null || content == null || ticks <= 0 || _hands.Count == 0) return;

            long hour = 3600L * SimClock.TicksPerSecond;

            for (int i = _hands.Count - 1; i >= 0; i--)
            {
                var hand = _hands[i];
                var def = content.Crew(hand.Kind);
                if (def == null) continue;

                hand.SinceWage += ticks;

                // Wages are due by the hour, and an hour of standing around costs the same as
                // an hour of work. That is what a wage is.
                bool gone = false;
                while (hand.SinceWage >= hour)
                {
                    hand.SinceWage -= hour;
                    long wage = (long)(def.WageCentsPerHour * company.Multiplier("wage", content));
                    if (company.Wallet.TrySpend(new Money(wage))) continue;

                    _hands.RemoveAt(i);
                    company.Unpaid++;
                    gone = true;
                    break;
                }

                if (gone || !hand.Posted) continue;

                if (hand.Post >= company.Factory.Count)
                {
                    hand.Post = -1;
                    continue;
                }

                Work(company, content, def, hand);
            }
        }

        /// <summary>
        /// What a posted hand does: it is the hand the machine wants, it fetches what the
        /// machine needs out of the box, and it carries what came out back.
        /// </summary>
        static void Work(CompanyState company, ContentDatabase content, CrewDef def, Apprentice hand)
        {
            var machine = company.Factory.At(hand.Post);
            if (machine == null) return;

            machine.Helper = true;

            Empty(company, machine);
            Fill(company, content, def, hand, machine);
        }

        /// <summary>Out of the output box and into the store, as far as there is room.</summary>
        static void Empty(CompanyState company, Machine machine)
        {
            foreach (var slot in machine.Output.Used())
            {
                int left = company.Store.Add(slot.Key, slot.Count);
                machine.Output.Remove(slot.Key, slot.Count - left);
            }
        }

        /// <summary>
        /// Keeps two cycles of every recipe in the input box, fetched out of the store. Now and
        /// then a piece is spoiled on the way, and that is what a cheap hand is cheap for.
        /// </summary>
        static void Fill(CompanyState company, ContentDatabase content, CrewDef def, Apprentice hand,
                         Machine machine)
        {
            var kind = content.Machine(machine.KindId);
            if (kind == null) return;

            for (int r = 0; r < kind.Recipes.Count; r++)
            {
                var recipe = content.Recipe(kind.Recipes[r]);
                if (recipe == null) continue;

                for (int i = 0; i < recipe.Input.Count; i++)
                {
                    var amount = recipe.Input[i];
                    var item = content.Item(amount.Item);
                    if (item == null) continue;

                    // A recipe that takes any grade does not say which one to fetch, and
                    // guessing is not this hand's job.
                    if (amount.TakesAnyGrade) continue;

                    string woodId = item.HasWood ? Wood(company, amount.Item, amount.Quality) : null;
                    if (item.HasWood && woodId == null) continue;

                    var key = new ItemKey(amount.Item, woodId, amount.Quality);

                    int want = amount.Count * 2;
                    int have = machine.Input.CountOf(key);
                    if (have >= want) continue;

                    int fetch = want - have;

                    int room = machine.Input.RoomFor(key);
                    if (fetch > room) fetch = room;

                    int stock = company.Store.CountOf(key);
                    if (fetch > stock) fetch = stock;
                    if (fetch <= 0) continue;

                    if (!company.Store.Remove(key, fetch)) continue;

                    int spoiled = Spoil(def, hand, fetch, company.Multiplier("mistake", content));
                    int left = fetch - spoiled;

                    if (left > 0) machine.Input.Add(key, left);
                }
            }
        }

        /// <summary>
        /// Which wood this hand reaches for: the one the box holds most of. A line fed one wood
        /// stays on one wood, and then the setup time is not paid twice an hour.
        /// </summary>
        static string Wood(CompanyState company, string itemId, Quality grade)
        {
            string best = null;
            int most = 0;

            foreach (var slot in company.Store.Used())
            {
                if (slot.Key.ItemId != itemId || slot.Key.WoodId == null) continue;
                if (slot.Key.Quality != grade || slot.Count <= most) continue;

                most = slot.Count;
                best = slot.Key.WoodId;
            }

            return best;
        }

        /// <summary>
        /// How many pieces of this handful go wrong. Counted out of what the hand has handled
        /// and spoiled so far and nothing else, so the same run spoils the same pieces.
        /// </summary>
        static int Spoil(CrewDef def, Apprentice hand, int pieces, float care)
        {
            float mistake = def.Mistake * care;
            if (mistake <= 0f || pieces <= 0) return 0;

            int every = (int)(1f / mistake);
            if (every < 1) return pieces;

            hand.Handled += pieces;

            int due = hand.Handled / every - hand.Spoiled;
            if (due <= 0) return 0;
            if (due > pieces) due = pieces;

            hand.Spoiled += due;
            return due;
        }
    }
}
