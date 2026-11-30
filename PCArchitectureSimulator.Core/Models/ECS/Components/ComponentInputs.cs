namespace ECSComponents;

using System;
using System.Collections.Immutable;

using DigitalLogicConcepts;
using Helpers;

internal readonly record struct ComponentInputs : IComponent<ComponentInputs>
{
    public readonly ImmutableArray<Node> Inputs;
    
    public ComponentInputs(ImmutableArray<Node> Inputs)
    {
        if (Inputs.IsDefault)
        {
            throw new ArgumentException("Inputs array cannot be default.", nameof(Inputs));
        }

        if (Inputs.Length == 0)
        {
            throw new ArgumentException("Inputs array cannot be empty.", nameof(Inputs));
        }

        this.Inputs = Inputs;
    }

    public ComponentInputs CloneSelf(CloneContext Context)
    {
        Node[] nodes = new Node[Inputs.Length];

        for (int i = 0; i < Inputs.Length; i++)
        {
            nodes[i] = Context.CloneSelf(Inputs[i]);
        }

        ComponentInputs clone = new ComponentInputs(ImmutableArray.Create(nodes));
        return clone;
    }
}