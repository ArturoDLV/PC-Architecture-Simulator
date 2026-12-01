namespace DigitalLogicConcepts;

using System;
using System.Collections.Generic;

using ECSEntities;
using Helpers;

internal sealed class Node : IDeepCloneable<Node>
{
    public readonly uint ID;

    #region Constructors

    public Node(uint ID)
    {
        this.ID = ID;
        this.Name = null;
        this.State = LogicState.HighImpedance;
    }

    public Node(uint ID, LogicState InitialState, string? Name)
    {
        this.ID = ID;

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

    public LogicState State {get; private set;}

    public void SetState(Pin DriverPin, LogicState State)
    {
        if (DriverPins.ContainsKey(DriverPin) == false)
        {
            throw new ArgumentException("Provided driver pin does not represent a driver for this node.", nameof(DriverPin));
        }

        if (Enum.IsDefined(State) == false)
        {
            throw new ArgumentException("State is not a valid LogicState value.", nameof(State));
        }

        if (DriverPins.Count == 1)
        {
            // The provided driver pin is the only driver for this node, so we can set the state directly.
            this.State = State;
            DriverPins[DriverPin] = State;
        }
        else
        {
            ResolveState(DriverPin, State);
        }
    }

    #endregion

    #region Connectors

    public readonly Dictionary<Pin, LogicState> DriverPins = new Dictionary<Pin, LogicState>();
    public readonly HashSet<Entity> ConsumerEntities = new HashSet<Entity>();

    private void ResolveState(Pin UpdatingPin, LogicState NewState)
    {
        DriverPins[UpdatingPin] = NewState;

        bool hasActiveDriver = false;
        bool hasHigh = false;
        bool hasLow = false;
        bool hasUnknown = false;

        foreach(KeyValuePair<Pin, LogicState> driver in DriverPins)
        {
            bool isPassive = driver.Key.IsPassive;
            LogicState driverState = driver.Value;

            if (driverState == LogicState.HighImpedance)
            {
                continue;
            }

            if ((isPassive == true) && (hasActiveDriver == true))
            {
                continue;
            }

            if ((isPassive == false) && (hasActiveDriver == false))
            {
                hasActiveDriver = true;

                hasHigh = false;
                hasLow = false;
                hasUnknown = false;
            }

            switch (driverState)
            {
                case LogicState.High:
                {
                    hasHigh = true;
                    continue;
                }

                case LogicState.Low:
                {
                    hasLow = true;
                    continue;
                }

                case LogicState.Unknown:
                {
                    hasUnknown = true;
                    continue;
                }
            }
        }

        if ((hasUnknown == true) || ((hasHigh == true) && (hasLow == true)))
        {
            State = LogicState.Unknown;
            return;
        }

        if (hasHigh == true)
        {
            State = LogicState.High;
            return;
        }

        if (hasLow == true)
        {
            State = LogicState.Low;
            return;
        }

        State = LogicState.HighImpedance;
        return;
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
        Node clone = new Node(this.ID, this.State, this.Name);
        Context.Register(this, clone);

        foreach (KeyValuePair<Pin, LogicState> driver in DriverPins)
        {
            Pin clonedPin = Context.CloneSelf(driver.Key);
            clone.DriverPins[clonedPin] = driver.Value;
        }

        foreach (Entity consumer in ConsumerEntities)
        {
            clone.ConsumerEntities.Add(consumer);
        }

        return clone;
    }
}