using System;

namespace WoodWorkshop.Core.Economy
{
    /// <summary>
    /// What the workshop finished in the last hour of its own time, and how much of that
    /// happened without a hand on it. Kept in buckets of one minute, so the number moves
    /// instead of jumping whenever a machine spits something out.
    ///
    /// None of this is saved. An hour of history that survived a restart would be a lie, and
    /// the first minute after loading tells the truth soon enough.
    /// </summary>
    public sealed class Tally
    {
        public const int Buckets = 60;
        public const double BucketSeconds = 60.0;
        public const double WindowSeconds = Buckets * BucketSeconds;

        readonly int[] _made = new int[Buckets];
        readonly int[] _hand = new int[Buckets];

        /// <summary>Which minute of the clock the newest bucket belongs to.</summary>
        long _minute = -1;

        /// <summary>The first minute anything was ever counted in, to judge a short run.</summary>
        long _first = -1;

        bool _told;
        float _toldRate, _toldAlone;

        /// <summary>
        /// On a guest: the two numbers as the host counted them. A guest makes nothing by
        /// itself, so it has nothing of its own to count.
        /// </summary>
        public void Tell(float perHour, float alone)
        {
            _told = true;
            _toldRate = perHour;
            _toldAlone = alone;
        }

        public void Made(double seconds, int count, bool byHand)
        {
            if (count <= 0) return;
            _told = false;

            Roll(seconds);
            if (_first < 0) _first = _minute;

            int at = (int)(((_minute % Buckets) + Buckets) % Buckets);
            _made[at] += count;
            if (byHand) _hand[at] += count;
        }

        /// <summary>Everything in the window, whoever made it.</summary>
        public int Total(double seconds)
        {
            Roll(seconds);
            return Sum(_made);
        }

        /// <summary>Pieces per hour, measured over as much of the window as the run is long.</summary>
        public float PerHour(double seconds)
        {
            if (_told) return _toldRate;

            Roll(seconds);

            int total = Sum(_made);
            if (total <= 0) return 0f;

            return (float)(total * 3600.0 / Span(seconds));
        }

        /// <summary>
        /// The part that came out of a machine, from zero to one. Nothing made means there is
        /// nothing to judge, so ask <see cref="Any"/> before showing it.
        /// </summary>
        public float Alone(double seconds)
        {
            if (_told) return _toldAlone;

            Roll(seconds);

            int total = Sum(_made);
            if (total <= 0) return 0f;

            return 1f - (float)Sum(_hand) / total;
        }

        public bool Any(double seconds) => _told ? _toldRate > 0f : Total(seconds) > 0;

        /// <summary>Everything out, for a fresh game or a loaded one.</summary>
        public void Clear()
        {
            Array.Clear(_made, 0, Buckets);
            Array.Clear(_hand, 0, Buckets);
            _minute = -1;
            _first = -1;
            _told = false;
        }

        /// <summary>How long the window really is: a run of ten minutes is not an hour.</summary>
        double Span(double seconds)
        {
            double ran = _first >= 0 ? seconds - _first * BucketSeconds : seconds;
            if (ran > WindowSeconds) ran = WindowSeconds;
            if (ran < BucketSeconds) ran = BucketSeconds;
            return ran;
        }

        /// <summary>
        /// Moves the newest bucket to where the clock is and wipes everything the window has
        /// left behind. A clock that jumped backwards, which happens when a save is loaded,
        /// wipes the lot.
        /// </summary>
        void Roll(double seconds)
        {
            long now = (long)Math.Floor(seconds / BucketSeconds);

            if (_minute < 0) { _minute = now; return; }
            if (now == _minute) return;

            if (now < _minute || now - _minute >= Buckets)
            {
                Array.Clear(_made, 0, Buckets);
                Array.Clear(_hand, 0, Buckets);
                _minute = now;
                _first = now;
                return;
            }

            for (long step = _minute + 1; step <= now; step++)
            {
                int at = (int)((step % Buckets + Buckets) % Buckets);
                _made[at] = 0;
                _hand[at] = 0;
            }

            _minute = now;
        }

        static int Sum(int[] values)
        {
            int total = 0;
            for (int i = 0; i < values.Length; i++) total += values[i];
            return total;
        }
    }
}
