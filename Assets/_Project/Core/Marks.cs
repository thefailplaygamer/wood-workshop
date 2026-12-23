using System.Collections.Generic;
using WoodWorkshop.Core.Simulation;

namespace WoodWorkshop.Core
{
    /// <summary>
    /// One sign in the room. Somebody stood here and left a word for the others: come here,
    /// fetch this, that one is broken, this corner is mine. It stands for a few minutes and
    /// then it is gone, because a workshop full of old signs says nothing.
    /// </summary>
    public sealed class Mark
    {
        /// <summary>Which kind out of marks.json: the word and the colour.</summary>
        public string Kind;

        /// <summary>The crew key of whoever put it there, so only they may take it away.</summary>
        public string By;

        public float X;
        public float Y;
        public float Z;

        /// <summary>Which floor it stands on, the same number the walking uses.</summary>
        public int Level;

        /// <summary>The tick it goes away on.</summary>
        public long Until;
    }

    /// <summary>
    /// Every sign in the workshop. The host keeps them, everybody sees them, and nobody saves
    /// them: a sign that outlives the evening is a note, and notes belong on the board.
    /// </summary>
    public sealed class Marks
    {
        /// <summary>How many one person may have standing at once.</summary>
        public const int Each = 4;

        /// <summary>How many there may be in the whole workshop, ten players counted in.</summary>
        public const int Most = 40;

        /// <summary>How close two signs may stand before the second one is the same spot.</summary>
        public const float Same = 1.2f;

        readonly List<Mark> _all = new List<Mark>();

        public IReadOnlyList<Mark> All => _all;
        public int Count => _all.Count;

        /// <summary>The sign of this person that stands at this spot, or null.</summary>
        public Mark At(string by, float x, float z, int level)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                var mark = _all[i];
                if (mark.By != by || mark.Level != level) continue;

                float dx = mark.X - x;
                float dz = mark.Z - z;
                if (dx * dx + dz * dz <= Same * Same) return mark;
            }

            return null;
        }

        /// <summary>
        /// Puts one down where somebody stands. A fifth sign pushes the oldest of that person
        /// over, so nobody can wallpaper the hall and nobody has to tidy up after them.
        /// </summary>
        public Mark Put(SimClock clock, Content.ContentDatabase content, string kind, string by,
                        float x, float y, float z, int level)
        {
            var def = content != null ? content.Mark(kind) : null;
            if (def == null || string.IsNullOrEmpty(by)) return null;

            if (_all.Count >= Most) return null;

            int mine = 0;
            Mark oldest = null;

            for (int i = 0; i < _all.Count; i++)
            {
                if (_all[i].By != by) continue;

                mine++;
                if (oldest == null || _all[i].Until < oldest.Until) oldest = _all[i];
            }

            if (mine >= Each && oldest != null) _all.Remove(oldest);

            var mark = new Mark
            {
                Kind = def.Id,
                By = by,
                X = x,
                Y = y,
                Z = z,
                Level = level,
                Until = clock.Tick + (long)(def.Minutes * 60.0 * SimClock.TicksPerSecond)
            };

            _all.Add(mark);
            return mark;
        }

        /// <summary>
        /// The next kind at the same spot, and nothing at all after the last one. That is how
        /// one key says four things: press again and the sign changes its mind.
        /// </summary>
        public Mark Turn(SimClock clock, Content.ContentDatabase content, Mark mark)
        {
            if (mark == null || content == null) return null;

            var kinds = content.MarkKinds;
            int at = -1;
            for (int i = 0; i < kinds.Count; i++) if (kinds[i].Id == mark.Kind) at = i;

            if (at < 0 || at + 1 >= kinds.Count)
            {
                _all.Remove(mark);
                return null;
            }

            var def = kinds[at + 1];
            mark.Kind = def.Id;
            mark.Until = clock.Tick + (long)(def.Minutes * 60.0 * SimClock.TicksPerSecond);

            return mark;
        }

        /// <summary>
        /// Takes one over as the host sent it, colour, word, place and all. Only a guest does
        /// this, and a guest never decides anything about a sign itself.
        /// </summary>
        public Mark Adopt(string kind, string by, float x, float y, float z, int level, long until)
        {
            if (string.IsNullOrEmpty(kind)) return null;

            var mark = new Mark
            {
                Kind = kind,
                By = by,
                X = x,
                Y = y,
                Z = z,
                Level = level,
                Until = until
            };

            _all.Add(mark);
            return mark;
        }

        /// <summary>One that already stood there, put back on the list.</summary>
        public void Adopt(Mark mark)
        {
            if (mark != null) _all.Add(mark);
        }

        public void Take(Mark mark)
        {
            if (mark != null) _all.Remove(mark);
        }

        /// <summary>Drops whatever has stood long enough. Called with the rest of the day.</summary>
        public void Step(SimClock clock)
        {
            for (int i = _all.Count - 1; i >= 0; i--)
                if (_all[i].Until <= clock.Tick) _all.RemoveAt(i);
        }

        /// <summary>Everything this person put up, when they leave the workshop.</summary>
        public void Forget(string by)
        {
            for (int i = _all.Count - 1; i >= 0; i--)
                if (_all[i].By == by) _all.RemoveAt(i);
        }

        public void Clear() => _all.Clear();
    }
}
