using System.Collections.Generic;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Core.Production
{
    /// <summary>A lamp standing somewhere in the works. Data, like everything else out there.</summary>
    public sealed class Lamp
    {
        public string KindId;
        public float X;
        public float Z;
    }

    /// <summary>
    /// Every lamp the firm has put up. No grid and no turning: a lamp is a point with a reach
    /// around it, and two of them in the same spot would be money for nothing, which is the one
    /// thing this refuses.
    /// </summary>
    public sealed class Lamps
    {
        readonly List<Lamp> _list = new List<Lamp>();

        /// <summary>Counted up whenever something changes, so the world is rebuilt once.</summary>
        public int Layout { get; private set; }

        public int Count => _list.Count;
        public Lamp At(int index) => index >= 0 && index < _list.Count ? _list[index] : null;

        /// <summary>How close two lamps may stand. Nearer than this and the second one is waste.</summary>
        public const float Apart = 1.5f;

        public Lamp Put(ContentDatabase content, string kindId, float x, float z, out string note)
        {
            note = null;

            var def = content != null ? content.Lamp(kindId) : null;
            if (def == null)
            {
                note = "lamp.nokind";
                return null;
            }

            if (Nearest(x, z, Apart) != null)
            {
                note = "lamp.taken";
                return null;
            }

            var lamp = new Lamp { KindId = kindId, X = x, Z = z };
            _list.Add(lamp);
            Layout++;
            return lamp;
        }

        /// <summary>Puts one back where it was read from a save, without asking anything.</summary>
        public void Adopt(Lamp lamp)
        {
            if (lamp == null) return;

            _list.Add(lamp);
            Layout++;
        }

        public bool Remove(Lamp lamp)
        {
            if (lamp == null || !_list.Remove(lamp)) return false;

            Layout++;
            return true;
        }

        public void Clear()
        {
            _list.Clear();
            Layout++;
        }

        /// <summary>The one nearest this spot, within reach, or none.</summary>
        public Lamp Nearest(float x, float z, float reach)
        {
            Lamp best = null;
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

        /// <summary>Whether one of these lights this spot, each by its own reach.</summary>
        public bool Lights(ContentDatabase content, float x, float z)
        {
            for (int i = 0; i < _list.Count; i++)
            {
                var lamp = _list[i];
                var def = content != null ? content.Lamp(lamp.KindId) : null;
                if (def == null || def.Reach <= 0f) continue;

                float dx = lamp.X - x;
                float dz = lamp.Z - z;

                if (dx * dx + dz * dz <= def.Reach * def.Reach) return true;
            }

            return false;
        }
    }
}
