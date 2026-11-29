using System;
using System.Collections.Generic;

using ECSComponents;

namespace ECSEntities
{

internal sealed class EntityManager
{
    private readonly ComponentDictionary Dictionary;
    private readonly EntityGroups Entities;
    private uint NextID;
    private readonly Stack<uint> FreedIDs = new Stack<uint>();

    public EntityManager(ComponentDictionary Dictionary, EntityGroups Entities)
    {
        ArgumentNullException.ThrowIfNull(Dictionary);
        ArgumentNullException.ThrowIfNull(Entities);

        this.Dictionary = Dictionary;
        this.Entities = Entities;
        this.NextID = 0;
    }

    #region Logic Device

    public uint CreateLogicDevice(ComponentDelay Delay, ComponentInputs Inputs, ComponentOutputs Outputs, ComponentLogic Logic)
    {
    }

    public bool TryDeleteLogicDevice(uint ID)
    {
    }

    #endregion

    #region Wire

    public uint CreateWire(double Length, ComponentInputs Input, ComponentOutputs Output, double PropagationRate = 7.5)
    {
    }

    public bool TryDeleteWire(uint ID)
    {
    }

    #endregion
}

}