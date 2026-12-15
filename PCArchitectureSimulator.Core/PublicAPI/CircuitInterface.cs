namespace PublicAPI;

using System;
using System.Collections.Generic;

using Helpers;
using DigitalLogicConcepts;
using Builders;
using ECSSystems;

/// <summary>
/// Exposes methods and properties that are part of the public API of the PC Architecture Simulator Core library.
/// </summary>
public sealed class CircuitInterface
{
    private SimulatorSystem? Simulation;
    private SavepointSystem? Savepoints;
    private List<DummyNode>? DummyNodes;
    private readonly CircuitBuilder Circuit = new CircuitBuilder();

    /// <summary>
    /// Adds a circuit expression to the circuit being built.
    /// This method should be called before building the circuit.
    /// Once the circuit is built, no further components can be added.
    /// </summary>
    /// <param name="Expression">The circuit expression to add.</param>
    /// <exception cref="InvalidOperationException">Thrown when trying to add to the circuit after it has been built.</exception>
    public void AddToCircuit(CircuitExpression Expression)
    {
        if (Simulation != null)
        {
            throw new InvalidOperationException("Cannot add to circuit after building is complete.");
        }

        List<String> postfixExpression = BinaryParser.Parse(Expression.Expression);
        Circuit.AddToCircuit(postfixExpression, Expression.InternalDelay, Expression.InputCapacitance, Expression.DriverResistance, Expression.WireLength, Expression.PropagationRate);
    }
    
    /// <summary>
    /// Builds the circuit based on the previously added components and prepares it for simulation.
    /// </summary>
    /// <exception cref="InvalidOperationException"></exception>
    public void BuildCircuit()
    {
        if (Simulation != null)
        {
            throw new InvalidOperationException("Circuit has already been built.");
        }

        Simulation = Circuit.BuildCircuit();
        Savepoints = new SavepointSystem();
    
        DummyNodes = new List<DummyNode>();
        foreach (uint id in Simulation.GetDummyNodeIDs())
        {
            DummyNodes.Add(Simulation.GetDummyNode(id));
        }
    }

    /// <summary>
    /// Changes the state of a specified input in the circuit simulation.
    /// </summary>
    /// <param name="InputName">The name of the input to change.</param>
    /// <param name="State">The new state of the input.</param>
    /// <exception cref="InvalidOperationException"></exception>
    /// <exception cref="ArgumentException"></exception>
    public void ChangeInput(string InputName, LogicState State)
    {
        if ((Simulation == null) || (DummyNodes == null))
        {
            throw new InvalidOperationException("Cannot change input before building the circuit.");
        }

        if (string.IsNullOrEmpty(InputName) == true)
        {
            throw new ArgumentException("Input name cannot be null or empty.", nameof(InputName));
        }

        if (Enum.IsDefined(State) == false)
        {
            throw new ArgumentException("Invalid logic state.", nameof(State));
        }

        Simulation.UpdateInputNode(InputName, State);
        foreach (DummyNode node in DummyNodes)
        {
            if (node.Name == InputName)
            {
                node.State = State;
                return;
            }
        }
    }

    /// <summary>
    /// Gets the current state of a specified node in the circuit simulation.
    /// </summary>
    /// <param name="InputName">The name of the node to get the state of.</param>
    /// <returns>The current state of the specified node.</returns>
    /// <exception cref="InvalidOperationException"></exception>
    /// <exception cref="ArgumentException"></exception>
    public LogicState GetNodeState(string InputName)
    {
        if ((Simulation == null) || (DummyNodes == null))
        {
            throw new InvalidOperationException("Cannot get node state before building the circuit.");
        }

        if (string.IsNullOrEmpty(InputName) == true)
        {
            throw new ArgumentException("Input name cannot be null or empty.", nameof(InputName));
        }

        foreach (DummyNode node in DummyNodes)
        {
            if (node.Name == InputName)
            {
                return node.State;
            }
        }

        throw new ArgumentException($"No node found with the name '{InputName}'.", nameof(InputName));
    }

    /// <summary>
    /// Advances the simulation to the next event, processing any changes in the circuit's state.
    /// </summary>
    /// <exception cref="InvalidOperationException"></exception>
    public void AdvanceToNextEvent()
    {
        if (Simulation == null)
        {
            throw new InvalidOperationException("Cannot advance simulation before building the circuit.");
        }

        Simulation.TryAdvanceToNextEvent();
    }
    
    /// <summary>
    /// Gets the current simulation time.
    /// </summary>
    /// <returns>The current simulation time.</returns>
    /// <exception cref="InvalidOperationException"></exception>
    public ulong GetCurrentSimulationTime()
    {
        if (Simulation == null)
        {
            throw new InvalidOperationException("Cannot get simulation time before building the circuit.");
        }

        return Simulation.SimulationTime;
    }

    /// <summary>
    /// Saves the current state of the simulation, allowing for future restoration to this point.
    /// </summary>
    /// <exception cref="InvalidOperationException"></exception>
    public void SaveSimulationState()
    {
        if ((Simulation == null) || (Savepoints == null))
        {
            throw new InvalidOperationException("Cannot save simulation state before building the circuit.");
        }

        Savepoints.TrySaveCurrentTimestamp(Simulation);
    }

    /// <summary>
    /// Restores the simulation to a previously saved state based on the provided timestamp. If no saved state exists for the given timestamp, an exception is thrown.
    /// </summary>
    /// <param name="timestamp">The timestamp of the saved state to restore.</param>
    /// <exception cref="InvalidOperationException"></exception>
    /// <exception cref="ArgumentException"></exception>
    public void RestoreSimulationState(ulong timestamp)
    {
        if ((Simulation == null) || (Savepoints == null))
        {
            throw new InvalidOperationException("Cannot restore simulation state before building the circuit.");
        }

        SimulatorSystem? saved = Savepoints.GetSavedTimestamp(timestamp);
        if (saved == null)
        {
            throw new ArgumentException($"No saved state found for timestamp {timestamp}.", nameof(timestamp));
        }

        Simulation = saved;
        DummyNodes = new List<DummyNode>();
        foreach (uint id in Simulation.GetDummyNodeIDs())
        {
            DummyNodes.Add(Simulation.GetDummyNode(id));
        }
    }
}