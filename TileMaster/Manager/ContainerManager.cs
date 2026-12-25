using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;

namespace TileMaster.Manager
{
    /// <summary>Owns the <see cref="Container"/>s of a world. Tiles refer to them with <see cref="Entity.Tiles.BaseTile.ContainerId"/>.</summary>
    public class ContainerManager
    {
        public Dictionary<Guid, Container> Containers = new Dictionary<Guid, Container>();

        public Container GetContainer(Guid id)
        {
            if (Containers.TryGetValue(id, out var container))
            {
                foreach (var item in container.Items.Where(x=>x.Value is not null))
                {
                    item.Value.Item = Global.ReferenceItems[item.Value.ItemId]; 
                }
                return container;
            }
            return null;
        }

        public bool HasItems(Guid? id)
        {
            return id.HasValue && Containers.TryGetValue(id.Value, out var container)
                && container.Items.Values.Any(slot => slot != null && slot.Quantity > 0);
        }

        public Container CreateContainer()
        {
            var container = new Container();
            Containers[container.Id] = container;
            return container;
        }

        public void RemoveContainer(Guid id)
        {
            if (Containers.ContainsKey(id))
            {
                Containers.Remove(id);
            }
        }
    }
}
