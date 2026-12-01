namespace DigitalLogicConcepts;

using System;
using System.Collections.Immutable;

using Helpers;

internal sealed class Pin : IDeepCloneable<Pin>
{
    public ImmutableArray<Node> ConnectedNodes {get; private set;}
    public LogicState LastSignal;
    public readonly bool IsPassive;

    public Pin(ImmutableArray<Node> ConnectedNodes, LogicState LastSignal = LogicState.HighImpedance, bool IsPassive = false)
    {
        if (ConnectedNodes.IsDefault)
        {
            throw new ArgumentException("Connected nodes array cannot be default.", nameof(ConnectedNodes));
        }

        if (ConnectedNodes.Length == 0)
        {
            throw new ArgumentException("Connected nodes cannot be empty.", nameof(ConnectedNodes));
        }

        this.ConnectedNodes = ConnectedNodes;
        this.LastSignal = LastSignal;
        this.IsPassive = IsPassive;
    }

    private Pin(LogicState LastSignal, bool IsPassive)
    {
        ConnectedNodes = ImmutableArray<Node>.Empty;
        this.LastSignal = LastSignal;
        this.IsPassive = IsPassive;
    }

    public Pin CloneSelf(CloneContext Context)
    {
        Pin clone = new Pin(this.LastSignal, this.IsPassive);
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