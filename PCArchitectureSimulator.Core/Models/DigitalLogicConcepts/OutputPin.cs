namespace DigitalLogicConcepts;

using System;
using System.Collections.Immutable;

using Helpers;

internal sealed class OutputPin : IDeepCloneable<OutputPin>
{
    public ImmutableArray<Node> ConnectedNodes {get; private set;}
    /// <summary>
    /// Ohm of resistance that the output pin presents to the connected nodes.
    /// </summary>
    public readonly uint? DrivingResistance;
    public LogicState LastSignal;
    public readonly bool IsPassive;

    public OutputPin(ImmutableArray<Node> ConnectedNodes, uint? DrivingResistance, LogicState LastSignal = LogicState.HighImpedance, bool IsPassive = false)
    {
        if (ConnectedNodes.IsDefault)
        {
            throw new ArgumentException("Connected nodes array cannot be default.", nameof(ConnectedNodes));
        }

        if (ConnectedNodes.Length == 0)
        {
            throw new ArgumentException("Connected nodes cannot be empty.", nameof(ConnectedNodes));
        }

        if (DrivingResistance == 0)
        {
            throw new ArgumentException("Driving resistance cannot be zero.", nameof(DrivingResistance));
        }   

        this.ConnectedNodes = ConnectedNodes;
        this.DrivingResistance = DrivingResistance;
        this.LastSignal = LastSignal;
        this.IsPassive = IsPassive;
    }

    private OutputPin(OutputPin Other)
    {
        ConnectedNodes = ImmutableArray<Node>.Empty;
        this.DrivingResistance = Other.DrivingResistance;
        this.LastSignal = Other.LastSignal;
        this.IsPassive = Other.IsPassive;
    }

    public OutputPin CloneSelf(CloneContext Context)
    {
        OutputPin clone = new OutputPin(this);
        Context.Register(this, clone);

        Node[] nodes = new Node[ConnectedNodes.Length];
        for (int i = 0; i < ConnectedNodes.Length; i++)
        {
            nodes[i] = Context.CloneSelf(ConnectedNodes[i]);
        }
        clone.ConnectedNodes = ImmutableArray.Create(nodes);

        return clone;
    }
}