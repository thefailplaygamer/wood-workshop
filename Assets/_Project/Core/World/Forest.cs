using System.Collections.Generic;

namespace WoodWorkshop.Core.World
{
    /// <summary>
    /// One patch of wood: a clump of trees at a place, not a ring around the yard. It belongs
    /// to a band out of the content files, and the band is what owns the logging right and the
    /// name, so a stand costs nothing to add and nothing in the save.
    /// </summary>
    public sealed class Stand
    {
        /// <summary>Stable within one seed: band and number, for example "ridge_1".</summary>
        public string Id;

        /// <summary>The band out of sectors.json this grew from.</summary>
        public string SectorId;

        public float X;
        public float Z;
        public float Radius;

        public int Trees;

        /// <summary>The woods in this patch, a part of what the band offers.</summary>
        public List<string> Woods = new List<string>();

        /// <summary>The right the band needs, empty for the wood behind the hall.</summary>
        public string Right;

        public float Away => UnityFreeMath.Length(X, Z);
    }

    /// <summary>
    /// Where the wood stands. Out of one number, the same forest comes out every time, on the
    /// host and on every guest, which is the only way a tree can be in the same place for
    /// everybody without sending a list of trees over the wire.
    ///
    /// The bands come from content, the patches from the seed: each band is broken into a few
    /// clumps that sit somewhere in its range instead of filling a whole ring.
    /// </summary>
    public sealed class Forest
    {
        readonly List<Stand> _stands = new List<Stand>();
        readonly Dictionary<string, Stand> _byId = new Dictionary<string, Stand>();

        public int Seed { get; private set; }

        public IReadOnlyList<Stand> Stands => _stands;

        public int Count => _stands.Count;

        public Stand At(int index) => index >= 0 && index < _stands.Count ? _stands[index] : null;

        public Stand Of(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;

            Stand found;
            return _byId.TryGetValue(id, out found) ? found : null;
        }

        /// <summary>The nearest stand whose middle is within reach of a point.</summary>
        public Stand Around(float x, float z)
        {
            Stand best = null;
            float closest = 0f;

            for (int i = 0; i < _stands.Count; i++)
            {
                var stand = _stands[i];

                float dx = stand.X - x;
                float dz = stand.Z - z;
                float away = dx * dx + dz * dz;

                float edge = (stand.Radius + 2f) * (stand.Radius + 2f);
                if (away > edge) continue;

                if (best != null && away >= closest) continue;

                best = stand;
                closest = away;
            }

            return best;
        }

        /// <summary>
        /// Lays out the whole wood. Every band is cut into as many patches as it asks for, and
        /// each patch gets its own place, size and mix of woods out of the seed.
        /// </summary>
        public static Forest Lay(int seed, Content.ContentDatabase content)
        {
            var forest = new Forest { Seed = seed };
            if (content == null) return forest;

            // The bands in the order they lie, near first, so the numbering does not jump
            // about when content changes order.
            var bands = new List<Content.SectorDef>();
            foreach (var pair in content.Sectors) bands.Add(pair.Value);

            bands.Sort((a, b) =>
            {
                int near = a.Inner.CompareTo(b.Inner);
                return near != 0 ? near : string.CompareOrdinal(a.Id, b.Id);
            });

            for (int b = 0; b < bands.Count; b++)
            {
                var band = bands[b];
                if (band.Woods.Count == 0) continue;

                int patches = band.Patches > 0 ? band.Patches : 2;

                for (int p = 0; p < patches; p++)
                {
                    var stand = Patch(seed, band, b, p, patches, forest);
                    forest._stands.Add(stand);
                    forest._byId[stand.Id] = stand;
                }
            }

            return forest;
        }

        /// <summary>
        /// One patch. Its wedge of the circle is fixed by its number, so two patches of a band
        /// never land on top of each other, and where it sits inside that wedge comes from the
        /// seed.
        /// </summary>
        static Stand Patch(int seed, Content.SectorDef band, int bandNumber, int number, int patches,
                           Forest laid)
        {
            string id = band.Id + "_" + number;

            float turn = Roll(seed, id, 1);
            float along = Roll(seed, id, 2);
            float size = Roll(seed, id, 3);
            float many = Roll(seed, id, 4);

            // Each patch owns a slice of the circle and may wander inside it, but not out of
            // it, and the whole band is turned a little by the seed.
            float slice = 360f / patches;
            float offset = Roll(seed, band.Id, 7) * slice;

            float angle = number * slice + offset + (turn - 0.5f) * slice * 0.7f;
            angle += bandNumber * 23f;

            // A patch never reaches out of its band, so a narrow band gets small patches
            // rather than trees standing in the next one.
            float room = (band.Outer - band.Inner) * 0.5f;

            float radius = 5f + size * 3.5f;
            if (radius > room) radius = room;
            if (radius < 2f) radius = 2f;

            float inner = band.Inner + radius;
            float outer = band.Outer - radius;
            if (outer < inner) outer = inner;

            float away = inner + (outer - inner) * along;

            float x = UnityFreeMath.Cos(angle) * away;
            float z = UnityFreeMath.Sin(angle) * away;

            // Where the works will stand there is no room for a patch, and a collection point in
            // the middle of a hall is worse than none. So it walks round the circle, a little
            // further each time and to both sides, until the ground is free.
            float asked = angle;

            for (int turnBy = 1; turnBy <= 45 && !Free(laid, x, z, radius); turnBy++)
            {
                angle = asked + (turnBy % 2 == 0 ? -1f : 1f) * ((turnBy + 1) / 2) * 8f;
                x = UnityFreeMath.Cos(angle) * away;
                z = UnityFreeMath.Sin(angle) * away;
            }

            var stand = new Stand
            {
                Id = id,
                SectorId = band.Id,
                X = x,
                Z = z,
                Radius = radius,
                Right = band.Right,
                Trees = 4 + (int)(many * (band.Trees / (float)patches))
            };

            // Which of the band's woods grow here. One always does, a second often.
            int first = (int)(Roll(seed, id, 5) * band.Woods.Count);
            if (first >= band.Woods.Count) first = band.Woods.Count - 1;

            stand.Woods.Add(band.Woods[first]);

            if (band.Woods.Count > 1 && Roll(seed, id, 6) > 0.35f)
            {
                int second = (first + 1) % band.Woods.Count;
                stand.Woods.Add(band.Woods[second]);
            }

            return stand;
        }

        List<TreeSpot> _spots;

        /// <summary>
        /// Every place a tree stands, out of the seed like the patches themselves. The world
        /// used to roll these while it was being built, and then one bought room more or less
        /// was enough to put every tree somewhere else than at the host.
        /// </summary>
        public IReadOnlyList<TreeSpot> Spots
        {
            get
            {
                if (_spots != null) return _spots;

                _spots = new List<TreeSpot>();
                for (int i = 0; i < _stands.Count; i++) Plant(_stands[i]);

                return _spots;
            }
        }

        public TreeSpot Spot(string id)
        {
            var spots = Spots;

            for (int i = 0; i < spots.Count; i++)
                if (spots[i].Id == id) return spots[i];

            return null;
        }

        /// <summary>Two trunks do not grow out of the same hole.</summary>
        const float Between = 1.5f;

        void Plant(Stand stand)
        {
            if (stand.Woods.Count == 0) return;

            int planted = 0, from = _spots.Count;

            for (int tries = 0; tries < stand.Trees * 12 && planted < stand.Trees; tries++)
            {
                float angle = Roll(Seed, stand.Id, 100 + tries * 3) * 360f;
                float away = stand.Radius *
                             (float)System.Math.Sqrt(Roll(Seed, stand.Id, 101 + tries * 3));

                float x = stand.X + UnityFreeMath.Cos(angle) * away;
                float z = stand.Z + UnityFreeMath.Sin(angle) * away;

                // Nothing grows where the works will stand, and the middle of the patch stays
                // clear for the collection point.
                if (Plots.Covers(x, z, 1.5f)) continue;
                if (UnityFreeMath.Length(x - stand.X, z - stand.Z) < 1.9f) continue;

                bool close = false;
                for (int i = from; i < _spots.Count && !close; i++)
                    close = UnityFreeMath.Length(x - _spots[i].X, z - _spots[i].Z) < Between;

                if (close) continue;

                _spots.Add(new TreeSpot
                {
                    Id = stand.Id + "/" + planted,
                    StandId = stand.Id,
                    SectorId = stand.SectorId,
                    WoodId = stand.Woods[planted % stand.Woods.Count],
                    X = x,
                    Z = z,
                    Height = 4.5f + Roll(Seed, stand.Id, 102 + tries * 3) * 3f
                });

                planted++;
            }
        }

        /// <summary>How far the middle of a patch keeps from the works: a landing and its machine.</summary>
        public const float Clearance = 4.5f;

        /// <summary>Whether a patch may lie here: not on the works, and not on another patch.</summary>
        static bool Free(Forest laid, float x, float z, float radius)
        {
            if (Plots.Covers(x, z, Clearance)) return false;

            for (int i = 0; i < laid._stands.Count; i++)
            {
                var other = laid._stands[i];
                if (UnityFreeMath.Length(x - other.X, z - other.Z) < (radius + other.Radius) * 0.9f)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// A number between zero and one out of the seed, a name and a counter. The same three
        /// always give the same number, which is what makes the wood the same everywhere.
        /// </summary>
        static float Roll(int seed, string name, int step)
        {
            ulong hash = 1469598103934665603UL;

            for (int i = 0; i < name.Length; i++)
            {
                hash ^= name[i];
                hash *= 1099511628211UL;
            }

            hash ^= (ulong)seed * 2654435761UL;
            hash *= 1099511628211UL;

            hash ^= (ulong)step * 40503UL;
            hash *= 1099511628211UL;

            // Splitmix, so near keys do not give near numbers.
            hash ^= hash >> 30;
            hash *= 0xbf58476d1ce4e5b9UL;
            hash ^= hash >> 27;
            hash *= 0x94d049bb133111ebUL;
            hash ^= hash >> 31;

            return (hash >> 11) / (float)(1UL << 53);
        }
    }

    /// <summary>
    /// The handful of sums the forest needs. The core knows no UnityEngine, and
    /// System.Math works in doubles, so the two of them live here and nobody has to think
    /// about it again.
    /// </summary>
    public static class UnityFreeMath
    {
        public static float Cos(float degrees) => (float)System.Math.Cos(degrees * 0.017453292519943295);
        public static float Sin(float degrees) => (float)System.Math.Sin(degrees * 0.017453292519943295);

        public static float Length(float x, float z) => (float)System.Math.Sqrt(x * x + z * z);
    }
}
