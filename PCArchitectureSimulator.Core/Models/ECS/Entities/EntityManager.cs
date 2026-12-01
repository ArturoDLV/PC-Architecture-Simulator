namespace ECSEntities;

using System;
using System.Collections.Generic;

using ECSComponents;

internal sealed class EntityManager
{
    private readonly ComponentDictionary Dictionary;
    private readonly List<Entity> Entities;
    private uint NextID;
    private readonly Stack<uint> FreedIDs = new Stack<uint>();

    public EntityManager(ComponentDictionary Dictionary, List<Entity> Entities)
    {
        ArgumentNullException.ThrowIfNull(Dictionary);
        ArgumentNullException.ThrowIfNull(Entities);

        if (Entities.Count != 0)
        {
            throw new ArgumentException("The entity list must be empty when initializing the EntityManager.", nameof(Entities));
        }

        this.Dictionary = Dictionary;
        this.Entities = Entities;
    }

    public Entity CreateLogicDevice(ComponentDelay Transmission, ComponentDelay RiseFall, ComponentInputs Inputs, ComponentOutputs Outputs, ComponentLogic Logic)
    {
        ArgumentNullException.ThrowIfNull(Logic);

        if (Transmission.Delay == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Transmission), "Transmission delay cannot be 0.");
        }

        if (RiseFall.Delay == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(RiseFall), "Rise/fall delay cannot be 0.");
        }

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

        Dictionary.TransmissionDelay.Add(id, Transmission);
        Dictionary.RiseFallDelay.Add(id, RiseFall);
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

    public Entity CreateWire(double Length, ComponentInputs Input, ComponentOutputs Output, double PropagationRate = 7.5)
    {
        if ((double.IsFinite(Length) == false) || (Length <= 0))
        {
            throw new ArgumentOutOfRangeException(nameof(Length), "Wire length must be a finite positive number.");
        }

        if ((double.IsFinite(PropagationRate) == false) || (PropagationRate <= 0))
        {
            throw new ArgumentOutOfRangeException(nameof(PropagationRate), "Propagation rate must be a finite positive number.");
        }

        if (Length * PropagationRate <= 0.5)
        {
            throw new ArgumentException("Wire length is too short for the given propagation rate, this produces a delay shorter than the smallest time unit (1ps).");
        }

        ValidateInputs(Input);
        ValidateOutputs(Output);

        if (Input.Inputs.Length != 1)
        {
            throw new ArgumentException("A wire must have exactly one input node.", nameof(Input));
        }

        if (Output.Outputs.Length != 1)
        {
            throw new ArgumentException("A wire must have exactly one output pin.", nameof(Output));
        }

        ValidateOutputOwnership(Output);

        ComponentDelay delay = new ComponentDelay((ulong)Math.Round(Length * PropagationRate, 0, MidpointRounding.ToEven));
        uint id = AllocateID();
        Entity entity = new Entity(id, EntityType.Wire);

        Dictionary.TransmissionDelay.Add(id, delay);
        Dictionary.InputNodes.Add(id, Input);
        Dictionary.OutputPins.Add(id, Output);

        RegisterEntityConnections(entity, Input, Output);
        Entities.Add(entity);

        return entity;
    }

    public bool TryDeleteWire(Entity E)
    {
        return TryDeleteEntity(E, EntityType.Wire);
    }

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
        Dictionary.TransmissionDelay.Remove(ID);
        Dictionary.RiseFallDelay.Remove(ID);
        Dictionary.InputNodes.Remove(ID);
        Dictionary.OutputPins.Remove(ID);
        Dictionary.Logic.Remove(ID);
    }

    private static void ValidateInputs(ComponentInputs Inputs)
    {
        if (Inputs.Inputs.IsDefaultOrEmpty)
        {
            throw new ArgumentException("Input nodes cannot be default or empty.", nameof(Inputs));
        }

        foreach (DigitalLogicConcepts.Node? node in Inputs.Inputs)
        {
            ArgumentNullException.ThrowIfNull(node);
        }
    }

    private static void ValidateOutputs(ComponentOutputs Outputs)
    {
        if (Outputs.Outputs.IsDefaultOrEmpty)
        {
            throw new ArgumentException("Output pins cannot be default or empty.", nameof(Outputs));
        }

        foreach (DigitalLogicConcepts.Pin? pin in Outputs.Outputs)
        {
            ArgumentNullException.ThrowIfNull(pin);

            if (pin.ConnectedNodes.IsDefaultOrEmpty)
            {
                throw new ArgumentException("Output pins must be connected to at least one node.", nameof(Outputs));
            }

            foreach (DigitalLogicConcepts.Node? node in pin.ConnectedNodes)
            {
                ArgumentNullException.ThrowIfNull(node);
            }
        }
    }

    private static void ValidateOutputOwnership(ComponentOutputs Outputs)
    {
        HashSet<DigitalLogicConcepts.Pin> pins = new HashSet<DigitalLogicConcepts.Pin>();
        foreach (DigitalLogicConcepts.Pin pin in Outputs.Outputs)
        {
            if (pins.Add(pin) == false)
            {
                throw new ArgumentException("An output pin cannot appear more than once.", nameof(Outputs));
            }

            HashSet<DigitalLogicConcepts.Node> connectedNodes = new HashSet<DigitalLogicConcepts.Node>();
            foreach (DigitalLogicConcepts.Node node in pin.ConnectedNodes)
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
        foreach (DigitalLogicConcepts.Node node in Inputs.Inputs)
        {
            node.ConsumerEntities.Add(E);
        }

        foreach (DigitalLogicConcepts.Pin pin in Outputs.Outputs)
        {
            foreach (DigitalLogicConcepts.Node node in pin.ConnectedNodes)
            {
                node.DriverPins.Add(pin, pin.LastSignal);
                node.SetState(pin, pin.LastSignal);
            }
        }
    }

    private static void UnregisterEntityInputs(Entity E, ComponentInputs Inputs)
    {
        foreach (DigitalLogicConcepts.Node node in Inputs.Inputs)
        {
            node.ConsumerEntities.Remove(E);
        }
    }

    private static void UnregisterEntityOutputs(ComponentOutputs Outputs)
    {
        foreach (DigitalLogicConcepts.Pin pin in Outputs.Outputs)
        {
            foreach (DigitalLogicConcepts.Node node in pin.ConnectedNodes)
            {
                if (node.DriverPins.ContainsKey(pin))
                {
                    node.SetState(pin, DigitalLogicConcepts.LogicState.HighImpedance);
                    node.DriverPins.Remove(pin);
                }
            }
        }
    }
}