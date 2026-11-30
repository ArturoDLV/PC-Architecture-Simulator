namespace DigitalLogicConcepts;

using System;
using System.Collections.Immutable;

using Helpers;

internal sealed class Pin : IDeepCloneable<Pin>
{
    private ImmutableArray<Node> ConnectedNodes;
    public readonly bool IsPassive;

    public Pin(ImmutableArray<Node> ConnectedNodes, bool IsPassive = false)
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
        this.IsPassive = IsPassive;
    }

    public void PropagateState(LogicState State)
    {
        if (Enum.IsDefined(State) == false)
        {
            throw new ArgumentException("State is not a valid LogicState value.", nameof(State));
        }

        foreach (Node node in ConnectedNodes)
        {
            node.SetState(this, State);
        }
    }

    private Pin(bool IsPassive)
    {
        ConnectedNodes = ImmutableArray<Node>.Empty;
        this.IsPassive = IsPassive;
    }

    public Pin CloneSelf(CloneContext Context)
    {
        Pin clone = new Pin(this.IsPassive);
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