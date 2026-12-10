namespace ECSEntities;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;

using ECSComponents;
using DigitalLogicConcepts;

internal sealed class EntityManager
{
    private readonly ComponentDictionary Dictionary;
    private readonly List<Entity> Entities;
    private uint NextID;
    private readonly Stack<uint> FreedIDs = new Stack<uint>();

    public EntityManager(ComponentDictionary Dictionary)
    {
        ArgumentNullException.ThrowIfNull(Dictionary);

        this.Dictionary = Dictionary;
        this.Entities = new List<Entity>();
    }

    public List<Entity> GetEntities()
    {
        return new List<Entity>(Entities);
    }

    #region Logic Device

    public Entity CreateLogicDevice(ComponentInputs Inputs, ComponentOutputs Outputs, ComponentLogic Logic)
    {
        ArgumentNullException.ThrowIfNull(Logic);

        ValidateInputs(Inputs);
        ValidateOutputs(Outputs);

        if ((Inputs.Inputs.Length < Logic.MinInputs) || (Inputs.Inputs.Length > Logic.MaxInputs))
        {
            throw new ArgumentException("Input count is outside the logic device's supported range.", nameof(Inputs));
        }

        if (Outputs.Outputs.Length != Logic.OutputCount)
        {
            throw new ArgumentException("Output count does not match the logic device's output count.", nameof(Outputs));
        }

        ValidateOutputOwnership(Outputs);

        uint id = AllocateID();
        Entity entity = new Entity(id, EntityType.LogicDevice);

        Dictionary.InputNodes.Add(id, Inputs);
        Dictionary.OutputPins.Add(id, Outputs);
        Dictionary.Logic.Add(id, Logic);

        RegisterEntityConnections(entity, Inputs, Outputs);
        Entities.Add(entity);

        return entity;
    }

    public bool TryDeleteLogicDevice(Entity E)
    {
        return TryDeleteEntity(E, EntityType.LogicDevice);
    }

    #endregion

    #region Wire

    public Entity CreateWire(double Length, InputPin Input, OutputPin Output, double PropagationRate = 7.5)
    {
        ArgumentNullException.ThrowIfNull(Input);
        ArgumentNullException.ThrowIfNull(Output);

        if ((double.IsFinite(Length) == false) || (Length <= 0))
        {
            throw new ArgumentOutOfRangeException(nameof(Length), "Wire length must be a finite positive number.");
        }

        if ((double.IsFinite(PropagationRate) == false) || (PropagationRate <= 0))
        {
            throw new ArgumentOutOfRangeException(nameof(PropagationRate), "Propagation rate must be a finite positive number.");
        }

        if (Input.InputCapacitance != null)
        {
            throw new ArgumentException("Input pin must have a null InputCapacitance when creating a wire.", nameof(Input));
        }

        if (Output.DrivingResistance != null)
        {
            throw new ArgumentException("Output pin must have a null DrivingResistance when creating a wire.", nameof(Output));
        }

        double propagationDelay = Length * PropagationRate;
        if (double.IsFinite(propagationDelay) == false)
        {
            throw new ArgumentOutOfRangeException(nameof(Length), "Computed wire delay must be finite.");
        }

        if (propagationDelay <= 0.5)
        {
            throw new ArgumentException("Wire length is too short for the given propagation rate, this produces a delay shorter than the smallest time unit (1ps).");
        }

        double roundedPropagationDelay = Math.Round(propagationDelay, 0, MidpointRounding.ToEven);
        if (roundedPropagationDelay > uint.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(Length), "Computed wire delay exceeds the supported range.");
        }

        ComponentInputs wireInput = new ComponentInputs(ImmutableArray.Create(Input), (uint)roundedPropagationDelay);
        ComponentOutputs wireOutput = new ComponentOutputs(ImmutableArray.Create(Output));
        ValidateInputs(wireInput);
        ValidateOutputs(wireOutput);
        ValidateOutputOwnership(wireOutput);

        uint id = AllocateID();
        Entity entity = new Entity(id, EntityType.Wire);

        Dictionary.InputNodes.Add(id, wireInput);
        Dictionary.OutputPins.Add(id, wireOutput);

        RegisterEntityConnections(entity, wireInput, wireOutput);
        Entities.Add(entity);

        return entity;
    }

    public bool TryDeleteWire(Entity E)
    {
        return TryDeleteEntity(E, EntityType.Wire);
    }

    #endregion

    #region Helpers

    private bool TryDeleteEntity(Entity E, EntityType Type)
    {
        if (E.Type != Type)
        {
            return false;
        }

        int index = FindEntityIndex(E);
        if (index < 0)
        {
            return false;
        }

        if (Dictionary.InputNodes.TryGetValue(E.ID, out ComponentInputs inputs))
        {
            UnregisterEntityInputs(E, inputs);
        }

        if (Dictionary.OutputPins.TryGetValue(E.ID, out ComponentOutputs outputs))
        {
            UnregisterEntityOutputs(outputs);
        }

        RemoveComponents(E.ID);
        Entities.RemoveAt(index);
        FreedIDs.Push(E.ID);
        return true;
    }

    private uint AllocateID()
    {
        if (FreedIDs.TryPop(out uint freedID) == true)
        {
            return freedID;
        }

        uint id = NextID;
        NextID++;
        return id;
    }

    private int FindEntityIndex(Entity E)
    {
        for (int i = 0; i < Entities.Count; i++)
        {
            if (Entities[i] == E)
            {
                return i;
            }
        }

        return -1;
    }

    private void RemoveComponents(uint ID)
    {
        Dictionary.InputNodes.Remove(ID);
        Dictionary.OutputPins.Remove(ID);
        Dictionary.Logic.Remove(ID);
    }

    private static void ValidateInputs(ComponentInputs Inputs)
    {
        if (Inputs.Inputs.IsDefaultOrEmpty)
        {
            throw new ArgumentException("Input pins cannot be default or empty.", nameof(Inputs));
        }

        if (Inputs.InternalDelay == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Inputs), "Internal delay cannot be 0.");
        }

        foreach (InputPin? inputPin in Inputs.Inputs)
        {
            ArgumentNullException.ThrowIfNull(inputPin);
            ArgumentNullException.ThrowIfNull(inputPin.SourceNode);
            if (inputPin.InputCapacitance == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(Inputs), "Input capacitance cannot be zero.");
            }
        }
    }

    private static void ValidateOutputs(ComponentOutputs Outputs)
    {
        if (Outputs.Outputs.IsDefaultOrEmpty)
        {
            throw new ArgumentException("Output pins cannot be default or empty.", nameof(Outputs));
        }

        foreach (OutputPin? pin in Outputs.Outputs)
        {
            ArgumentNullException.ThrowIfNull(pin);

            if (pin.ConnectedNodes.IsDefaultOrEmpty)
            {
                throw new ArgumentException("Output pins must be connected to at least one node.", nameof(Outputs));
            }

            if (pin.DrivingResistance == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(Outputs), "Driving resistance cannot be zero.");
            }

            foreach (Node? node in pin.ConnectedNodes)
            {
                ArgumentNullException.ThrowIfNull(node);
            }
        }
    }

    private static void ValidateOutputOwnership(ComponentOutputs Outputs)
    {
        HashSet<OutputPin> pins = new HashSet<OutputPin>();
        foreach (OutputPin pin in Outputs.Outputs)
        {
            if (pins.Add(pin) == false)
            {
                throw new ArgumentException("An output pin cannot appear more than once.", nameof(Outputs));
            }

            HashSet<Node> connectedNodes = new HashSet<Node>();
            foreach (Node node in pin.ConnectedNodes)
            {
                if (connectedNodes.Add(node) == false)
                {
                    throw new ArgumentException("An output pin cannot connect to the same node more than once.", nameof(Outputs));
                }

                if (node.DriverPins.ContainsKey(pin))
                {
                    throw new ArgumentException("An output pin is already registered as a driver.", nameof(Outputs));
                }
            }
        }
    }

    private static void RegisterEntityConnections(Entity E, ComponentInputs Inputs, ComponentOutputs Outputs)
    {
        foreach (InputPin inputPin in Inputs.Inputs)
        {
            Node sourceNode = inputPin.SourceNode ?? throw new InvalidOperationException("Input pin has a null SourceNode.");
            sourceNode.ConsumerEntities.Add(E);
        }

        foreach (OutputPin pin in Outputs.Outputs)
        {
            foreach (Node node in pin.ConnectedNodes)
            {
                node.DriverPins.Add(pin, pin.LastSignal);
                node.SetState(pin, pin.LastSignal);
            }
        }
    }

    private static void UnregisterEntityInputs(Entity E, ComponentInputs Inputs)
    {
        foreach (InputPin inputPin in Inputs.Inputs)
        {
            Node sourceNode = inputPin.SourceNode ?? throw new InvalidOperationException("Input pin has a null SourceNode.");
            sourceNode.ConsumerEntities.Remove(E);
        }
    }

    private static void UnregisterEntityOutputs(ComponentOutputs Outputs)
    {
        foreach (OutputPin pin in Outputs.Outputs)
        {
            foreach (Node node in pin.ConnectedNodes)
            {
                if (node.DriverPins.ContainsKey(pin))
                {
                    node.SetState(pin, LogicState.HighImpedance);
                    node.DriverPins.Remove(pin);
                }
            }
        }
    }

    #endregion
}