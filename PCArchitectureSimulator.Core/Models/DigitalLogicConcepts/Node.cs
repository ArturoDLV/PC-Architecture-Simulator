namespace DigitalLogicConcepts;

using System;
using System.Collections.Generic;

using Helpers;

internal sealed class Node : IDeepCloneable<Node>
{
    private LogicState State;
    private readonly HashSet<uint> DriversIDs = new HashSet<uint>();
    private string? Name;

    public Node()
    {
        this.Name = null;
        this.State = LogicState.HighImpedance;
    }

    public void SetState(uint DriverID, LogicState State)
    {
        if (DriversIDs.Contains(DriverID) == false)
        {
            throw new ArgumentException("Provided driver ID does not represent a driver for this node.", nameof(DriverID));
        }

        if (Enum.IsDefined(State) == false)
        {
            throw new ArgumentException("State is not a valid LogicState value.", nameof(State));
        }

        this.State = State;
    }

    public LogicState GetState()
    {
        return this.State;
    }

    public void AddDriver(uint DriverID)
    {
        if (DriversIDs.Contains(DriverID) == true)
        {
            throw new ArgumentException("Provided driver ID is already a driver for this node.", nameof(DriverID));
        }

        if (DriversIDs.Count != 0)
        {
            throw new InvalidOperationException("Cannot have more than one driver for a node.");
        }

        DriversIDs.Add(DriverID);
    }

    public void SetName(string Name)
    {
        if ((Name.Length == 0) || (Name.IsWhiteSpace() == true))
        {
            throw new ArgumentException("Name cannot be empty or whitespace.", nameof(Name));
        }

        this.Name = Name;
    }

    public string? GetName()
    {
        return this.Name;
    }
    
    public Node(LogicState InitialState, string? Name)
    {
        if (Name != null && (Name.Length == 0 || Name.IsWhiteSpace() == true))
        {
            throw new ArgumentException("Name cannot be empty or whitespace.", nameof(Name));
        }

        if (Enum.IsDefined(InitialState) == false)
        {
            throw new ArgumentException("Initial state is not a valid LogicState value.", nameof(InitialState));
        }

        this.Name = Name;
        this.State = InitialState;
    }

    public Node CloneSelf(CloneContext Context)
    {
        Node clone = new Node(this.State, this.Name);
        Context.Register(this, clone);

        foreach (uint driverID in DriversIDs)
        {
            clone.DriversIDs.Add(driverID);
        }

        return clone;
    }
}