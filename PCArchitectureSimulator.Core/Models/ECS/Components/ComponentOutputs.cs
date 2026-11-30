namespace ECSComponents;

using System;
using System.Collections.Immutable;

using DigitalLogicConcepts;
using Helpers;

internal readonly record struct ComponentOutputs : IComponent<ComponentOutputs>
{
    public readonly ImmutableArray<Node> Outputs;
    
    public ComponentOutputs(ImmutableArray<Node> Outputs)
    {
        if (Outputs.IsDefault)
        {
            throw new ArgumentException("Outputs array cannot be default.", nameof(Outputs));
        }

        if (Outputs.Length == 0)
        {
            throw new ArgumentException("Outputs array cannot be empty.", nameof(Outputs));
        }

        this.Outputs = Outputs;
    }

    public ComponentOutputs CloneSelf(CloneContext Context)
    {
        Node[] nodes = new Node[Outputs.Length];

        for (int i = 0; i < Outputs.Length; i++)
        {
            nodes[i] = Context.CloneSelf(Outputs[i]);
        }

        ComponentOutputs clone = new ComponentOutputs(ImmutableArray.Create(nodes));
        return clone;
    }
}