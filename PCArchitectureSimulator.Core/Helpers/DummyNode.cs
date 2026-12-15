namespace Helpers;

using System;
using System.Collections.Generic;

using DigitalLogicConcepts;

/// <summary>
/// A node devoid of any logic or reference.
/// It serves as a bridge between two or more copies of a node to communicate a state change.
/// This is primarily used for the simulation system to keep internal nodes immutable to the outside world,
///     while still allowing the simulation to notify the state of the node.
/// </summary>
/// <param name="ID">The ID of the node it represents. This connects the dummy node to the actual nodes.</param>
/// <param name="Name">The name of the node.</param>
/// <param name="State">The currently assigned state of the node.</param>
internal sealed class DummyNode(uint ID, LogicState State, String? Name = null)
{
    public readonly uint ID = ID;
    public readonly String? Name = Name;
    public readonly List<String> Names = new List<String>(Name == null ? Array.Empty<String>() : [Name]);
    public LogicState State = State;

    public DummyNode(uint ID, LogicState State, IEnumerable<String> Names)
        : this(ID, State)
    {
        this.Names.AddRange(Names);
    }
}