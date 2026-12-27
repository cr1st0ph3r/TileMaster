using System;
using System.Diagnostics;

namespace TileMaster.Helper
{
    public enum TimedPart
    {
        /// <summary>From one frame to the next, with everything in between.</summary>
        Frame,
        Update,
        Plants,
        LoadChunks,
        UnloadChunks,
        Draw,
        /// <summary>Runs on another thread, so it only slows down the frames if there are not enough cores.</summary>
        Light,
        /// <summary>Pauses of the garbage collector, which can be in the middle of any other part.</summary>
        GarbageCollection
    }

    /// <summary>
    /// The longest that each part of a frame took in the last few seconds. A stutter is a single slow frame, which doesn't
    /// show in the framerate or in an average.
    /// </summary>
    public class FrameTimings
    {
        public const int Seconds = 5;

        private static readonly int PartCount = Enum.GetValues<TimedPart>().Length;

        // The slowest of each second, in milliseconds. The oldest second is replaced by the next one
        private readonly double[,] _slowest = new double[Seconds, PartCount];
        private readonly double[] _current = new double[PartCount];
        private int _second;
        private double _secondTime;
        private long _frameStart;
        private TimeSpan _pauses;

        /// <summary>Milliseconds of the slowest frame for a part.</summary>
        public double GetSlowest(TimedPart part)
        {
            double slowest = 0;
            for (int i = 0; i < Seconds; i++) slowest = Math.Max(slowest, _slowest[i, (int)part]);
            return slowest;
        }

        /// <summary>Call at the start of each frame. The one before ends here.</summary>
        public void NextFrame()
        {
            long now = Stopwatch.GetTimestamp();
            var pauses = GC.GetTotalPauseDuration();
            if (_frameStart != 0)
            {
                Add(TimedPart.GarbageCollection, (pauses - _pauses).TotalMilliseconds);
                EndFrame(Stopwatch.GetElapsedTime(_frameStart, now).TotalMilliseconds);
            }
            _frameStart = now;
            _pauses = pauses;
        }

        /// <summary>Call while the game is paused or in the menu, or that time would count as one long frame.</summary>
        public void Stop()
        {
            _frameStart = 0;
            Array.Clear(_current);
        }

        /// <summary>Adds to the time a part took in this frame.</summary>
        public void Add(TimedPart part, double milliseconds) => _current[(int)part] += milliseconds;

        /// <summary>Times a part until the result is disposed.</summary>
        public Measurement Measure(TimedPart part) => new Measurement(this, part);

        /// <summary>Called by <see cref="NextFrame"/>, with how long the frame took.</summary>
        public void EndFrame(double milliseconds)
        {
            _current[(int)TimedPart.Frame] = milliseconds;
            for (int i = 0; i < PartCount; i++) _slowest[_second, i] = Math.Max(_slowest[_second, i], _current[i]);
            Array.Clear(_current);

            _secondTime += milliseconds;
            if (_secondTime < 1000) return;

            _secondTime = 0;
            _second = (_second + 1) % Seconds;
            for (int i = 0; i < PartCount; i++) _slowest[_second, i] = 0;
        }

        public readonly ref struct Measurement
        {
            private readonly FrameTimings _timings;
            private readonly TimedPart _part;
            private readonly long _start;

            internal Measurement(FrameTimings timings, TimedPart part)
            {
                _timings = timings;
                _part = part;
                _start = Stopwatch.GetTimestamp();
            }

            public void Dispose() => _timings.Add(_part, Stopwatch.GetElapsedTime(_start).TotalMilliseconds);
        }
    }
}
