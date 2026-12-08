using System;

namespace WoodWorkshop.Core.Simulation
{
    /// <summary>
    /// Fixed step clock for everything that produces. Ten steps per second, counted in whole
    /// steps, so a run at time scale 1000 ends in the same state as a run in real time. Player
    /// movement and the hand minigames do not use this.
    ///
    /// Time is carried in microseconds as a long, not in seconds as a double. Summing 1/60 of a
    /// second six hundred times in floating point loses a step, which would mean two machines
    /// drift apart depending on frame rate.
    /// </summary>
    public sealed class SimClock
    {
        public const int TicksPerSecond = 10;
        public const double SecondsPerTick = 1.0 / TicksPerSecond;

        const long MicrosPerSecond = 1000000L;
        const long MicrosPerTick = MicrosPerSecond / TicksPerSecond;

        /// <summary>Upper limit per call so a high time scale cannot freeze the game.</summary>
        public int MaxTicksPerAdvance = 4000;

        double _scale = 1.0;
        long _carryMicros;

        public long Tick { get; private set; }
        public long TotalTicksRun { get; private set; }

        public double TimeScale
        {
            get => _scale;
            set => _scale = value < 0.0 ? 0.0 : (value > 10000.0 ? 10000.0 : value);
        }

        public double Seconds => Tick * SecondsPerTick;

        /// <summary>Feeds real seconds in and returns how many steps are due.</summary>
        public int Advance(double realSeconds)
        {
            if (realSeconds <= 0.0 || _scale <= 0.0) return 0;
            return Consume((long)Math.Round(realSeconds * _scale * MicrosPerSecond));
        }

        /// <summary>
        /// Runs a stretch of game time in one go, for the shift that ran while nobody played.
        /// Ignores the time scale on purpose.
        /// </summary>
        public int AdvanceSeconds(double gameSeconds)
        {
            if (gameSeconds <= 0.0) return 0;
            return Consume((long)Math.Round(gameSeconds * MicrosPerSecond), ignoreCap: true);
        }

        int Consume(long micros, bool ignoreCap = false)
        {
            if (micros <= 0L) return 0;

            _carryMicros += micros;
            if (_carryMicros < MicrosPerTick) return 0;

            long due = _carryMicros / MicrosPerTick;
            _carryMicros -= due * MicrosPerTick;

            if (!ignoreCap && due > MaxTicksPerAdvance)
            {
                due = MaxTicksPerAdvance;
                _carryMicros = 0L;
            }

            Tick += due;
            TotalTicksRun += due;
            return (int)due;
        }

        public void ResetTo(long tick)
        {
            Tick = tick;
            _carryMicros = 0L;
        }
    }
}
