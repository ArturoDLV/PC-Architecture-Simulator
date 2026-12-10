namespace DigitalLogicConcepts;

using System;
using System.Collections.Generic;

using ECSEntities;
using Helpers;

internal sealed class Node : IDeepCloneable<Node>
{
    public readonly uint ID;
    public readonly String? Name;

    #region Constructors

    public Node(uint ID, String Name)
    {
        this.ID = ID;
        this.State = LogicState.Unknown;
        this.Name = Name;
    }

    public Node(uint ID, LogicState InitialState)
    {
        this.ID = ID;
        this.State = InitialState;
        this.Name = null;
    }

    public Node(uint ID, String? Name, LogicState InitialState)
    {
        this.ID = ID;
        this.State = InitialState;
        this.Name = Name;
    }

    #endregion

    #region Logic State

    public LogicState State {get; private set;}

    public void SetState(OutputPin DriverPin, LogicState State)
    {
        if (DriverPins.ContainsKey(DriverPin) == false)
        {
            throw new ArgumentException("Provided driver pin does not represent a driver for this node.", nameof(DriverPin));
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

    public readonly Dictionary<OutputPin, LogicState> DriverPins = new Dictionary<OutputPin, LogicState>();
    public readonly HashSet<Entity> ConsumerEntities = new HashSet<Entity>();

    private void ResolveState(OutputPin UpdatingPin, LogicState NewState)
    {
        DriverPins[UpdatingPin] = NewState;

        bool hasActiveDriver = false;
        bool hasHigh = false;
        bool hasLow = false;
        bool hasUnknown = false;

        foreach(KeyValuePair<OutputPin, LogicState> driver in DriverPins)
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

    public Node CloneSelf(CloneContext Context)
    {
        Node clone = new Node(this.ID, this.Name, this.State);
        Context.Register(this, clone);

        foreach (KeyValuePair<OutputPin, LogicState> driver in DriverPins)
        {
            OutputPin clonedPin = Context.CloneSelf(driver.Key);
            clone.DriverPins[clonedPin] = driver.Value;
        }

        foreach (Entity consumer in ConsumerEntities)
        {
            clone.ConsumerEntities.Add(consumer);
        }

        return clone;
    }
}