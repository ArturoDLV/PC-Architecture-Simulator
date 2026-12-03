namespace ECSComponents;

using System;
using System.Collections.Immutable;

using DigitalLogicConcepts;
using Helpers;

internal readonly record struct ComponentOutputs : IComponent<ComponentOutputs>
{
    public readonly ImmutableArray<OutputPin> Outputs;
    
    public ComponentOutputs(ImmutableArray<OutputPin> Outputs)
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
        OutputPin[] pins = new OutputPin[Outputs.Length];

        for (int i = 0; i < Outputs.Length; i++)
        {
            pins[i] = Context.CloneSelf(Outputs[i]);
        }

        ComponentOutputs clone = new ComponentOutputs(ImmutableArray.Create(pins));
        return clone;
    }
}