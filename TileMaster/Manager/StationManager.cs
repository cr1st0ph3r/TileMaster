using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using TileMaster.Entity;
using TileMaster.Model;

namespace TileMaster.Manager
{
    /// <summary>
    /// Owns the <see cref="ProcessingStation"/>s of a world. They keep working while their chunk is not loaded.
    /// Tiles refer to them with <see cref="Entity.Tiles.BaseTile.ContainerId"/>.
    /// </summary>
    public class StationManager
    {
        // Concurrent because lighting looks stations up from its own thread
        private ConcurrentDictionary<Guid, ProcessingStation> _stations = new ConcurrentDictionary<Guid, ProcessingStation>();

        /// <summary>Saving can run on another thread, and must not see a craft that is only half done.</summary>
        private readonly object _lock = new object();

        /// <summary>Enough for alloys, which take two metals.</summary>
        public const int InputSlots = 2;

        /// <summary>Enough for smelting what is made of two materials, see <see cref="SmeltingRules"/>.</summary>
        public const int OutputSlots = 2;

        public ProcessingStation Create(string type)
        {
            var station = new ProcessingStation(type, InputSlots, OutputSlots);
            _stations[station.Id] = station;
            return station;
        }

        public ProcessingStation Get(Guid? id) => id.HasValue && _stations.TryGetValue(id.Value, out var station) ? station : null;

        public bool IsWorking(Guid? id) => Get(id)?.IsWorking == true;

        /// <summary>Removes a station and returns it, or null if there was none.</summary>
        public ProcessingStation Remove(Guid? id) => id.HasValue && _stations.TryRemove(id.Value, out var station) ? station : null;

        /// <summary>Lets every station work for some time.</summary>
        /// <returns>True if any of them started or stopped, which changes the light around it.</returns>
        public bool Update(double seconds, IReadOnlyList<Recipe> recipes)
        {
            bool changed = false;
            lock (_lock)
            {
                foreach (var (_, station) in _stations)
                {
                    bool wasWorking = station.IsWorking;
                    station.Update(seconds, recipes);
                    changed |= wasWorking != station.IsWorking;
                }
            }
            return changed;
        }

        public void Save(Stream stream)
        {
            lock (_lock)
            {
                JsonSerializer.Serialize(stream, _stations);
            }
        }

        public void Load(Stream stream)
        {
            var stations = JsonSerializer.Deserialize<ConcurrentDictionary<Guid, ProcessingStation>>(stream);
            foreach (var station in stations.Values)
            {
                foreach (var slot in station.GetContents()) slot.Item = Global.ReferenceItems[slot.ItemId];
                // Those saved before there were alloys have only one
                for (int i = 0; i < InputSlots; i++) station.Inputs.TryAdd(i, null);
                // And those saved before gear could be smelted have only one output
                for (int i = 0; i < OutputSlots; i++) station.Outputs.TryAdd(i, null);
            }
            _stations = stations;
        }
    }
}
