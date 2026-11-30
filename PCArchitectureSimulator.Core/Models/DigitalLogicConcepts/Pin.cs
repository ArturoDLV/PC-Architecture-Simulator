namespace DigitalLogicConcepts;

using System;
using System.Collections.Immutable;

using Helpers;

internal sealed class Pin : IDeepCloneable<Pin>
{
    private ImmutableArray<Node> ConnectedNodes;

    public Pin(ImmutableArray<Node> ConnectedNodes)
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
    }

    public Node GetNode(int Index)
    {
        return ConnectedNodes[Index];
    }

    private Pin()
    {
        ConnectedNodes = ImmutableArray<Node>.Empty;
    }

    public Pin CloneSelf(CloneContext Context)
    {
        Pin clone = new Pin();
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