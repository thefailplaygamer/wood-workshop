using System.Collections.Generic;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Simulation;

namespace WoodWorkshop.Core.Economy
{
    /// <summary>
    /// What the trade pays today, and what it pays once you have dumped two thousand of the
    /// same dowel on it. The first part moves on its own, the second one is your own doing.
    ///
    /// Everything here comes out of the tick and out of what was sold, never out of a random
    /// number: the host and a save made from it have to quote the same price.
    /// </summary>
    public sealed class Market
    {
        /// <summary>
        /// How long one set of prices stands. Twice a shift, so prices are something you can
        /// wait out but not something you have to watch.
        /// </summary>
        public const double RoundSeconds = 2.0 * 3600.0;

        /// <summary>How far prices move on their own, down and up.</summary>
        public const float Low = 0.82f;
        public const float High = 1.24f;

        /// <summary>
        /// How many pieces of one kind it takes to push its price down by half. Counted across
        /// rounds, so dumping everything at once is the expensive way to sell.
        /// </summary>
        public const int GlutPieces = 600;

        /// <summary>What the trade will not go below, however much it is offered.</summary>
        public const float Floor = 0.45f;

        /// <summary>Which round the piles below belong to.</summary>
        public long Round;

        readonly Dictionary<string, int> _sold = new Dictionary<string, int>();

        public IReadOnlyDictionary<string, int> Sold => _sold;

        public void Clear()
        {
            _sold.Clear();
            Round = 0;
        }

        /// <summary>Puts a pile back, as it came out of a save or off the wire.</summary>
        public void Adopt(string itemId, int pieces)
        {
            if (!string.IsNullOrEmpty(itemId) && pieces > 0) _sold[itemId] = pieces;
        }

        public static long RoundOf(SimClock clock)
        {
            if (clock == null) return 0;

            return (long)(clock.Seconds / RoundSeconds);
        }

        /// <summary>
        /// Moves the piles on when a new round begins. Half of what was sold is forgotten per
        /// round, so a glutted price comes back by itself if you leave it alone.
        /// </summary>
        public void Refresh(SimClock clock)
        {
            long now = RoundOf(clock);
            if (now <= Round) return;

            long rounds = now - Round;
            Round = now;

            if (_sold.Count == 0) return;

            var ids = new List<string>(_sold.Keys);

            for (int i = 0; i < ids.Count; i++)
            {
                int left = _sold[ids[i]];

                for (long step = 0; step < rounds && left > 0; step++) left /= 2;

                if (left > 0) _sold[ids[i]] = left;
                else _sold.Remove(ids[i]);
            }
        }

        /// <summary>
        /// What the trade pays for this kind right now, as a factor on the plain value. The
        /// kind, not the piece: wood and grade are already in the value itself.
        /// </summary>
        public float Factor(string itemId, SimClock clock)
        {
            if (string.IsNullOrEmpty(itemId)) return 1f;

            float factor = Mood(itemId, RoundOf(clock));

            int sold;
            if (_sold.TryGetValue(itemId, out sold) && sold > 0)
                factor *= (float)GlutPieces / (GlutPieces + sold);

            return factor < Floor ? Floor : factor;
        }

        /// <summary>
        /// How the trade feels about this kind this round. Out of the round and the name, so
        /// every table in the world quotes the same number without asking anybody.
        /// </summary>
        public static float Mood(string itemId, long round)
        {
            if (string.IsNullOrEmpty(itemId)) return 1f;

            uint roll = Roll(Hash(itemId), round);
            float span = High - Low;

            return Low + span * (roll % 1000) / 999f;
        }

        /// <summary>
        /// What a pile is worth at today's price, rounded once at the end so a hundred pieces
        /// are worth a hundred times one piece.
        /// </summary>
        public Money Value(ItemKey key, ContentDatabase content, SimClock clock, int count = 1)
        {
            if (count <= 0) return Money.Zero;

            var plain = Pricing.ValueOf(key, content, count);

            return new Money((long)System.Math.Round(plain.Cents * Factor(key.ItemId, clock)));
        }

        /// <summary>
        /// Notes that this much was sold. The next price for that kind is lower, and that is
        /// the whole point of a market.
        /// </summary>
        public void Took(string itemId, int pieces)
        {
            if (string.IsNullOrEmpty(itemId) || pieces <= 0) return;

            int had;
            _sold[itemId] = _sold.TryGetValue(itemId, out had) ? had + pieces : pieces;
        }

        /// <summary>How many pieces of this kind the trade has taken lately.</summary>
        public int Glut(string itemId)
        {
            int sold;
            return !string.IsNullOrEmpty(itemId) && _sold.TryGetValue(itemId, out sold) ? sold : 0;
        }

        static long Hash(string text)
        {
            // A name turned into a number the same way everywhere, because string hashing is
            // not promised to be the same between two runs.
            long hash = 2166136261L;

            for (int i = 0; i < text.Length; i++)
            {
                hash ^= text[i];
                hash *= 16777619L;
            }

            return hash & 0x7fffffffL;
        }

        static uint Roll(long seed, long round)
        {
            ulong x = (ulong)seed * 6364136223846793005UL + (ulong)round * 1442695040888963407UL;
            x ^= x >> 33;
            x *= 0xff51afd7ed558ccdUL;
            x ^= x >> 33;

            return (uint)(x & 0x7fffffff);
        }
    }
}
