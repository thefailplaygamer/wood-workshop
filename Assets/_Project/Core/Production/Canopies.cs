using System.Collections.Generic;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Core.Production
{
    /// <summary>A roof on posts, standing out in the yard. Data, like everything else out there.</summary>
    public sealed class Canopy
    {
        public string KindId;
        public float X;
        public float Z;

        /// <summary>Quarter turns only, so two of them can meet edge to edge.</summary>
        public float Yaw;
    }

    /// <summary>
    /// Every canopy the firm has put up. They snap to the half metre, which is the whole trick:
    /// two canopies on the same grid meet without a gap, and a row of them is one roof.
    /// </summary>
    public sealed class Canopies
    {
        readonly List<Canopy> _list = new List<Canopy>();

        /// <summary>Counted up whenever something changes, so the world is rebuilt once.</summary>
        public int Layout { get; private set; }

        public int Count => _list.Count;
        public Canopy At(int index) => index >= 0 && index < _list.Count ? _list[index] : null;

        /// <summary>The grid everything out in the yard sits on.</summary>
        public const float Step = 0.5f;

        /// <summary>The nearest point on the grid.</summary>
        public static float Snap(float value) =>
            (float)System.Math.Round(value / Step) * Step;

        /// <summary>Quarter turns, the same way a machine is turned.</summary>
        public static float Quarter(float yaw) => Factory.Quarter(yaw);

        /// <summary>How wide and deep this one is once it is turned.</summary>
        public static void Span(CanopyDef def, float yaw, out float wide, out float deep)
        {
            float x = def != null && def.SizeX > 0f ? def.SizeX : Step;
            float z = def != null && def.SizeZ > 0f ? def.SizeZ : Step;

            bool turned = ((int)(Quarter(yaw) / 90f) & 1) == 1;
            wide = turned ? z : x;
            deep = turned ? x : z;
        }

        /// <summary>
        /// Puts one up. The spot is snapped first, so what the player aimed at and what the
        /// roof covers are the same rectangle. Overlapping is refused: two roofs in one place
        /// are a mistake, not a thicker roof.
        /// </summary>
        public Canopy Put(ContentDatabase content, string kindId, float x, float z, float yaw,
                          out string note)
        {
            note = null;

            var def = content != null ? content.Canopy(kindId) : null;
            if (def == null)
            {
                note = "canopy.nokind";
                return null;
            }

            float at = Snap(x);
            float by = Snap(z);
            float turn = Quarter(yaw);

            if (Overlaps(content, at, by, turn, def, null))
            {
                note = "canopy.taken";
                return null;
            }

            var canopy = new Canopy { KindId = kindId, X = at, Z = by, Yaw = turn };
            _list.Add(canopy);
            Layout++;
            return canopy;
        }

        /// <summary>Puts one back where it was read from a save, without asking anything.</summary>
        public void Adopt(Canopy canopy)
        {
            if (canopy == null) return;

            _list.Add(canopy);
            Layout++;
        }

        public bool Remove(Canopy canopy)
        {
            if (canopy == null || !_list.Remove(canopy)) return false;

            Layout++;
            return true;
        }

        public void Clear()
        {
            _list.Clear();
            Layout++;
        }

        /// <summary>The one nearest this spot, within reach, or none.</summary>
        public Canopy Nearest(float x, float z, float reach)
        {
            Canopy best = null;
            float nearest = reach * reach;

            for (int i = 0; i < _list.Count; i++)
            {
                float dx = _list[i].X - x;
                float dz = _list[i].Z - z;
                float far = dx * dx + dz * dz;

                if (far > nearest) continue;

                nearest = far;
                best = _list[i];
            }

            return best;
        }

        /// <summary>Whether a spot has one of these over it.</summary>
        public bool Covers(ContentDatabase content, float x, float z)
        {
            for (int i = 0; i < _list.Count; i++)
            {
                var canopy = _list[i];
                var def = content != null ? content.Canopy(canopy.KindId) : null;
                if (def == null) continue;

                float wide, deep;
                Span(def, canopy.Yaw, out wide, out deep);

                if (x >= canopy.X - wide / 2f && x <= canopy.X + wide / 2f &&
                    z >= canopy.Z - deep / 2f && z <= canopy.Z + deep / 2f)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Whether a roof of this size at this spot would lie on top of another one. Edge to
        /// edge is allowed and is the point: a hair less than the full span is compared, or two
        /// roofs that share an edge would each call the other an overlap.
        /// </summary>
        public bool Overlaps(ContentDatabase content, float x, float z, float yaw, CanopyDef def,
                             Canopy except)
        {
            float wide, deep;
            Span(def, yaw, out wide, out deep);

            const float hair = 0.01f;

            for (int i = 0; i < _list.Count; i++)
            {
                var other = _list[i];
                if (other == except) continue;

                var theirs = content != null ? content.Canopy(other.KindId) : null;
                if (theirs == null) continue;

                float wide2, deep2;
                Span(theirs, other.Yaw, out wide2, out deep2);

                bool apartX = System.Math.Abs(other.X - x) >= (wide + wide2) / 2f - hair;
                bool apartZ = System.Math.Abs(other.Z - z) >= (deep + deep2) / 2f - hair;

                if (!apartX && !apartZ) return true;
            }

            return false;
        }
    }
}
