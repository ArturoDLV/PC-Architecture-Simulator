using System.Collections.Generic;

using Helpers;

namespace ECSEntities
{

internal sealed class EntityGroups : IDeepCloneable<EntityGroups>
{
    public readonly HashSet<uint> LogicDevices = new HashSet<uint>();
    public readonly HashSet<uint> Wires = new HashSet<uint>();

    public EntityGroups CloneSelf(CloneContext Context)
    {
        EntityGroups clone = new EntityGroups();
        Context.Register(this, clone);

        foreach (uint ID in LogicDevices)
        {
            clone.LogicDevices.Add(ID);
        }

        foreach (uint ID in Wires)
        {
            clone.Wires.Add(ID);
        }

        return clone;
    }
}

}