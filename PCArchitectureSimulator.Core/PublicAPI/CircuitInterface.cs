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
    /// Adds a circuit to the simulator based on the provided boolean expression and circuit parameters.
    /// </summary>
    /// <param name="Expression">The boolean expression representing the circuit. Must be valid</param>
    /// <param name="InternalDelay">The internal delay of the circuit's gates.</param>
    /// <param name="InputCapacitance">The input capacitance of the circuit</param>
    /// <param name="DriverResistance">The driver resistance of the circuit</param>
    /// <param name="WireLength">The length of the wire in the circuit</param>
    /// <param name="PropagationRate">The rate at which signals propagate through wires</param>
    /// <exception cref="ArgumentException"></exception>
    public void AddToCircuit(string Expression, uint InternalDelay, uint InputCapacitance, uint DriverResistance, double WireLength, double PropagationRate)
    {
        if (Simulation != null)
        {
            throw new InvalidOperationException("Cannot add to circuit after building is complete.");
        }

        if (BinaryParser.IsAlphabet(Expression) == false)
        {
            throw new ArgumentException("Expression must contain only valid characters.", nameof(Expression));
        }

        if (InternalDelay == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(InternalDelay), "Internal delay cannot be 0.");
        }

        if (BinaryParser.ValidateSyntax(Expression) != null)
        {
            throw new ArgumentException("Expression has invalid syntax.", nameof(Expression));
        }

        if (InputCapacitance == 0)
        {
            throw new ArgumentException("Input capacitance must be greater than zero.", nameof(InputCapacitance));
        }

        if (DriverResistance == 0)
        {
            throw new ArgumentException("Driver resistance must be greater than zero.", nameof(DriverResistance));
        }

        if (double.IsNaN(WireLength) || double.IsInfinity(WireLength))
        {
            throw new ArgumentException("Wire length must be a valid number.", nameof(WireLength));
        }
        if (WireLength <= 0)
        {
            throw new ArgumentException("Wire length must be greater than zero.", nameof(WireLength));
        }

        if (double.IsNaN(PropagationRate) || double.IsInfinity(PropagationRate))
        {
            throw new ArgumentException("Propagation rate must be a valid number.", nameof(PropagationRate));
        }
        if (PropagationRate <= 0)
        {
            throw new ArgumentException("Propagation rate must be greater than zero.", nameof(PropagationRate));
        }

        List<String> prefixExpression = BinaryParser.Parse(Expression);
        Circuit.AddToCircuit(prefixExpression, InternalDelay, InputCapacitance, DriverResistance, WireLength, PropagationRate);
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
        Savepoints = new SavepointSystem(Simulation);
    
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

        Savepoints.TrySaveCurrentTimestamp();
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