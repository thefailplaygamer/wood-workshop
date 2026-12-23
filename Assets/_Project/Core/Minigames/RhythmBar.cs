namespace WoodWorkshop.Core.Minigames
{
    /// <summary>
    /// The timing bar behind every piece of handwork: a marker runs back and forth, hitting the
    /// green counts, missing it costs.
    ///
    /// It gets harder with every good hit and easier with every miss, so it settles at whatever
    /// the player can actually do instead of being one fixed difficulty for everyone.
    /// </summary>
    public sealed class RhythmBar
    {
        public float WideHalf = 0.085f;
        public float NarrowHalf = 0.022f;
        public float SlowSpeed = 1.15f;
        public float SpeedStep = 0.16f;
        /// <summary>How much the green shrinks per good hit.</summary>
        public float Tighten = 0.82f;

        /// <summary>How many good hits in a row have piled up. Misses take it back down.</summary>
        public int Level { get; private set; }
        public float Phase { get; private set; } = 0.5f;
        /// <summary>Where the green sits. Fixed for an axe, jumping for finer work.</summary>
        public float Centre { get; private set; } = 0.5f;

        int _direction = 1;
        int _seed = 4711;

        public float Half
        {
            get
            {
                float half = WideHalf;
                for (int i = 0; i < Level; i++) half *= Tighten;
                return half < NarrowHalf ? NarrowHalf : half;
            }
        }

        public float Speed => SlowSpeed + SpeedStep * Level;

        /// <summary>
        /// How far the marker stands beside the middle of the green, left of it below nought.
        /// This is what a stroke says when it travels, because the green sits somewhere else on
        /// every screen.
        /// </summary>
        public float Beside => Phase - Centre;

        public bool InBand => Hits(Beside);

        bool Hits(float beside) => (beside < 0f ? -beside : beside) <= Half;

        /// <summary>
        /// Moves the green somewhere else. Work that wants a mark hit rather than a beat kept
        /// uses this, so the player has to look instead of counting.
        /// </summary>
        public void Shuffle()
        {
            _seed = _seed * 1103515245 + 12345;
            float spot = ((_seed >> 12) & 0xFFFF) / 65535f;
            Centre = 0.18f + spot * 0.64f;
        }

        public void Advance(float deltaTime)
        {
            if (deltaTime <= 0f) return;

            Phase += _direction * Speed * deltaTime;
            while (Phase > 1f || Phase < 0f)
            {
                if (Phase > 1f) { Phase = 2f - Phase; _direction = -1; }
                if (Phase < 0f) { Phase = -Phase; _direction = 1; }
            }
        }

        /// <summary>One swing or one stroke. True when it landed in the green.</summary>
        public bool Strike() => Strike(Beside);

        /// <summary>
        /// The same for a marker that was seen on another screen. What counts is where it stood
        /// for the person who pressed, and not how long the message took to get here.
        /// </summary>
        public bool Strike(float beside)
        {
            bool good = Hits(beside);
            if (good) Level++;
            else if (Level > 0) Level--;
            return good;
        }

        /// <summary>
        /// On a guest who watches somebody else: how hard it is and where the green sits, as the
        /// host has it. The marker keeps running where it is.
        /// </summary>
        public void Follow(int level, float centre)
        {
            Level = level < 0 ? 0 : level;
            Centre = centre < 0f ? 0f : (centre > 1f ? 1f : centre);
        }

        /// <summary>
        /// Puts the bar into a state somebody names, for the console and the tests.
        /// </summary>
        public void Overwrite(int level, float phase)
        {
            Level = level < 0 ? 0 : level;
            Phase = phase < 0f ? 0f : (phase > 1f ? 1f : phase);
        }

        public void Reset()
        {
            Level = 0;
            Phase = 0.5f;
            Centre = 0.5f;
            _direction = 1;
        }
    }
}
