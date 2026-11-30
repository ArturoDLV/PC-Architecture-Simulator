namespace ECSEntities;

using System.Collections.Generic;

using Helpers;

internal sealed class EntityGroups : IDeepCloneable<EntityGroups>
{
    public readonly HashSet<Entity> LogicDevices = new HashSet<Entity>();
    public readonly HashSet<Entity> Wires = new HashSet<Entity>();

    public EntityGroups CloneSelf(CloneContext Context)
    {
        EntityGroups clone = new EntityGroups();
        Context.Register(this, clone);

        foreach (Entity E in LogicDevices)
        {
            clone.LogicDevices.Add(E);
        }

        foreach (Entity E in Wires)
        {
            clone.Wires.Add(E);
        }

        return clone;
    }
}