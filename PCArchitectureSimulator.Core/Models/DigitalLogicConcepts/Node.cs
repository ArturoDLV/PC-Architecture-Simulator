namespace DigitalLogicConcepts;

using System;
using System.Collections.Generic;

using Helpers;

internal sealed class Node : IDeepCloneable<Node>
{
    #region Constructors

    public Node()
    {
        this.Name = null;
        this.State = LogicState.HighImpedance;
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

    #endregion

    #region Logic State

    private LogicState State;

    public void SetState(Pin DriverPin, LogicState State)
    {
        if (DriverPins.Contains(DriverPin) == false)
        {
            throw new ArgumentException("Provided driver pin does not represent a driver for this node.", nameof(DriverPin));
        }

        if (Enum.IsDefined(State) == false)
        {
            throw new ArgumentException("State is not a valid LogicState value.", nameof(State));
        }

        this.State = State;
    }

    public LogicState GetState(Pin ConsumerPin)
    {
        if (ConsumerPins.Contains(ConsumerPin) == false)
        {
            throw new ArgumentException("Provided consumer pin does not represent a consumer for this node.", nameof(ConsumerPin));
        }

        return this.State;
    }

    #endregion

    #region Connectors

    private readonly HashSet<Pin> DriverPins = new HashSet<Pin>();

    public void AddDriver(Pin DriverPin)
    {
        if (DriverPins.Contains(DriverPin) == true)
        {
            throw new ArgumentException("Provided driver pin is already a driver for this node.", nameof(DriverPin));
        }

        if (DriverPins.Count != 0)
        {
            throw new InvalidOperationException("Cannot have more than one driver for a node.");
        }

        DriverPins.Add(DriverPin);
    }

    private readonly HashSet<Pin> ConsumerPins = new HashSet<Pin>();

    public void AddConsumer(Pin ConsumerPin)
    {
        if (ConsumerPins.Contains(ConsumerPin) == true)
        {
            throw new ArgumentException("Provided consumer pin is already a consumer for this node.", nameof(ConsumerPin));
        }

        ConsumerPins.Add(ConsumerPin);
    }

    #endregion

    private string? Name;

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

    public Node CloneSelf(CloneContext Context)
    {
        Node clone = new Node(this.State, this.Name);
        Context.Register(this, clone);

        foreach (Pin driver in DriverPins)
        {
            Pin clonedPin = Context.CloneSelf(driver);
            clone.AddDriver(clonedPin);
        }

        foreach (Pin consumer in ConsumerPins)
        {
            Pin clonedPin = Context.CloneSelf(consumer);
            clone.AddDriver(clonedPin);
        }

        return clone;
    }
}