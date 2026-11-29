using System;
using System.Collections.Generic;

using Helpers;
using ECSEntities;
using ECSComponents;
using DigitalLogicConcepts;

namespace ECSSystems
{

internal sealed class SimulatorSystem : ISystem
{
    private readonly ComponentDictionary Components;
    private readonly EntityGroups Entities;
    private ulong SimulationTime;
    private readonly PriorityQueue<List<SignalEvent>, ulong> EventQueue = new PriorityQueue<List<SignalEvent>, ulong>();

    public SimulatorSystem(ComponentDictionary Components, EntityGroups Entities)
    {
        ArgumentNullException.ThrowIfNull(Components);
        ArgumentNullException.ThrowIfNull(Entities);

        CloneContext context = new CloneContext();

        this.Components = Components.CloneSelf(context);
        this.Entities = Entities.CloneSelf(context);
        this.SimulationTime = 0;
    }

    public ulong GetSimulationTime()
    {
        return SimulationTime;
    }
    
    public void AdvanceByPs(ulong Picoseconds = 1)
    {
        if (Picoseconds == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Picoseconds), "Simulated time cannot be 0.");
        }

        SimulationTime += Picoseconds;
    }

    private readonly record struct SignalEvent
    {
        public readonly Node Target;
        public readonly LogicState State;

        public SignalEvent(Node Target, LogicState State)
        {
            ArgumentNullException.ThrowIfNull(Target);

            this.Target = Target;
            this.State = State;
        }
    }
}

}