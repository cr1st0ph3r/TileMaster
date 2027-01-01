using System;
using System.Collections.Generic;

namespace TileMaster.Manager
{
    /// <summary>
    /// Decides when the grass, the moss, the wild plants and the vines of each chunk grow. Loaded chunks take turns, because all of them at once take long
    /// enough to be seen as a stutter. Those that are not loaded don't grow, but make up for the time once they are back.
    /// Only the time that is played counts, like for the saplings.
    /// </summary>
    public class GrowthManager
    {
        /// <summary>Seconds between two ticks of the same chunk.</summary>
        public const double Interval = 5;

        /// <summary>
        /// The most passes a chunk takes to make up for the time it was not loaded, however long that was. Grass and moss
        /// spread one tile in each.
        /// </summary>
        public const int MaxCatchUpPasses = 10;

        private readonly Map.Map map;

        /// <summary>When the chunks that are not loaded grew for the last time, by their 1-based id. Those never loaded are not here.</summary>
        private Dictionary<int, double> _lastGrown = new Dictionary<int, double>();

        /// <summary>The chunks that still have to grow in this round.</summary>
        private readonly Queue<int> _round = new Queue<int>();
        private double _chunksPerSecond;
        private double _chunksDue;

        /// <summary>What the loaded chunks still have to make up for. Each pass counts as several ticks.</summary>
        private readonly Dictionary<int, (int Passes, double TicksPerPass)> _missed = new Dictionary<int, (int, double)>();
        private readonly Queue<int> _catchUp = new Queue<int>();

        public GrowthManager(Map.Map map)
        {
            this.map = map;
        }

        /// <summary>Seconds played in this world.</summary>
        public double Time { get; private set; }

        /// <param name="seconds">The time since the last call.</param>
        /// <param name="onlyChunk">The 1-based id of the only chunk to do it in, or null for all.</param>
        public void Update(double seconds, int? onlyChunk = null)
        {
            Time += seconds;
            if (_round.Count == 0)
            {
                for (int id = 1; id <= map.Chunks.Length; id++)
                {
                    if (map.Chunks[id - 1] != null && (onlyChunk == null || onlyChunk == id)) _round.Enqueue(id);
                }
                _chunksPerSecond = _round.Count / Interval;
            }

            _chunksDue += seconds * _chunksPerSecond;
            while (_chunksDue >= 1 && _round.TryDequeue(out int id))
            {
                _chunksDue--;
                Grow(id, 1);
            }

            // A round is never made up for, however long the step was
            if (_round.Count == 0) _chunksDue %= 1;

            if (onlyChunk == null) CatchUp();
        }

        /// <summary>Runs one pass of one chunk. They take turns, so what grows can go from one to the next.</summary>
        private void CatchUp()
        {
            while (_catchUp.TryDequeue(out int id))
            {
                if (!_missed.TryGetValue(id, out var missed)) continue; // unloaded in the meantime

                Grow(id, missed.TicksPerPass);
                if (missed.Passes > 1)
                {
                    _missed[id] = (missed.Passes - 1, missed.TicksPerPass);
                    _catchUp.Enqueue(id);
                }
                else _missed.Remove(id);
                return;
            }
        }

        /// <summary>Does nothing if the chunk is not loaded.</summary>
        private void Grow(int chunkId, double ticks)
        {
            map.grass.GrowGrass(chunkId, ticks);
            map.moss.GrowMoss(chunkId, ticks);
            map.plants.GrowPlants(chunkId, ticks);
            map.vines.GrowVines(chunkId, ticks);
        }

        /// <summary>Must be called after a chunk is put in the map.</summary>
        public void OnChunkLoaded(int chunkId)
        {
            if (!_lastGrown.Remove(chunkId, out double lastGrown)) return;

            double ticks = (Time - lastGrown) / Interval;
            if (ticks < 1) return;

            int passes = (int)Math.Min(ticks, MaxCatchUpPasses);
            _missed[chunkId] = (passes, ticks / passes);
            _catchUp.Enqueue(chunkId);
        }

        /// <summary>Must be called when a chunk is taken out of the map.</summary>
        public void OnChunkUnloaded(int chunkId)
        {
            _lastGrown[chunkId] = GetLastGrown(chunkId);
            _missed.Remove(chunkId);
        }

        /// <summary>For a loaded chunk. In the past if it still has to make up for some time.</summary>
        private double GetLastGrown(int chunkId) =>
            _missed.TryGetValue(chunkId, out var missed) ? Time - missed.Passes * missed.TicksPerPass * Interval : Time;

        /// <summary>When each chunk that was ever loaded grew for the last time, as it has to be saved.</summary>
        public Dictionary<int, double> GetSaveData()
        {
            var data = new Dictionary<int, double>(_lastGrown);
            for (int id = 1; id <= (map.Chunks?.Length ?? 0); id++)
            {
                if (map.Chunks[id - 1] != null) data[id] = GetLastGrown(id);
            }
            return data;
        }

        /// <summary>Goes on from a save. Must be called before any chunk is loaded.</summary>
        public void Restore(double time, Dictionary<int, double> lastGrown)
        {
            Time = time;
            _lastGrown = new Dictionary<int, double>(lastGrown);
            _round.Clear();
            _missed.Clear();
            _catchUp.Clear();
        }

        /// <summary>The chance that something happens at least once in several ticks.</summary>
        public static double GetChance(double chancePerTick, double ticks) => 1 - Math.Pow(1 - chancePerTick, ticks);
    }
}
