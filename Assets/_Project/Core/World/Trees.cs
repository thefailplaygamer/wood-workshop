using System.Collections.Generic;

namespace WoodWorkshop.Core.World
{
    /// <summary>
    /// One place a tree grows, for good. The tree on it may be down and growing back, the
    /// place and its name stay.
    /// </summary>
    public sealed class TreeSpot
    {
        /// <summary>The patch and a number, for example "home_1/4". The same on every computer.</summary>
        public string Id;
        public string StandId;
        public string SectorId;
        public string WoodId;
        public float X;
        public float Z;
        public float Height;
    }

    /// <summary>
    /// Which trees are down. Everything that is not on this list stands in full height, so a
    /// workshop nobody fells in saves and sends nothing at all.
    ///
    /// The clock is the one of the simulation. A tree grows while the game runs and not while
    /// somebody looks at it, and host and guests see the same sapling.
    /// </summary>
    public sealed class Trees
    {
        public sealed class Stump
        {
            public string Id;

            /// <summary>The tick it came down, and how many ticks it needs to grow back.</summary>
            public long Since;
            public long Takes;
        }

        readonly List<Stump> _down = new List<Stump>();

        public IReadOnlyList<Stump> Down => _down;
        public int Count => _down.Count;

        /// <summary>Counts every change, so whoever draws the wood knows when to look again.</summary>
        public int Version { get; private set; }

        public Stump Of(string id)
        {
            for (int i = 0; i < _down.Count; i++)
                if (_down[i].Id == id) return _down[i];

            return null;
        }

        /// <summary>A tree comes down. False when it already was.</summary>
        public bool Fell(string id, long now, long takes)
        {
            if (string.IsNullOrEmpty(id) || Of(id) != null) return false;

            Adopt(id, now, takes);
            return true;
        }

        public void Adopt(string id, long since, long takes)
        {
            if (string.IsNullOrEmpty(id)) return;

            _down.Add(new Stump { Id = id, Since = since, Takes = takes < 1 ? 1 : takes });
            Version++;
        }

        /// <summary>
        /// On a guest: the list as the host has it. Only a list that differs is taken over, so
        /// nobody draws the wood again for nothing.
        /// </summary>
        public void Follow(List<Stump> down)
        {
            bool same = down.Count == _down.Count;

            for (int i = 0; same && i < down.Count; i++)
                same = down[i].Id == _down[i].Id && down[i].Since == _down[i].Since &&
                       down[i].Takes == _down[i].Takes;

            if (same) return;

            _down.Clear();
            _down.AddRange(down);
            Version++;
        }

        /// <summary>From nought for a fresh stump to one for a tree that can be felled again.</summary>
        public float Grown(string id, long now)
        {
            var stump = Of(id);
            if (stump == null) return 1f;

            float share = (now - stump.Since) / (float)stump.Takes;
            return share < 0f ? 0f : (share > 1f ? 1f : share);
        }

        /// <summary>Takes everything off the list that has grown back.</summary>
        public void Step(long now)
        {
            for (int i = _down.Count - 1; i >= 0; i--)
            {
                if (now - _down[i].Since < _down[i].Takes) continue;

                _down.RemoveAt(i);
                Version++;
            }
        }

        /// <summary>Everything stands again. The console uses it, and so does a new wood.</summary>
        public int Clear()
        {
            int had = _down.Count;
            _down.Clear();
            Version++;
            return had;
        }
    }
}
