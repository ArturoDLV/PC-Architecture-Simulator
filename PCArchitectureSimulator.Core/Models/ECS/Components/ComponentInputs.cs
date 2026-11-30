namespace ECSComponents;

using System;
using System.Collections.Immutable;

using DigitalLogicConcepts;
using Helpers;

internal readonly record struct ComponentInputs : IComponent<ComponentInputs>
{
    public readonly ImmutableArray<Pin> Inputs;
    
    public ComponentInputs(ImmutableArray<Pin> Inputs)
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
        Pin[] pins = new Pin[Inputs.Length];

        for (int i = 0; i < Inputs.Length; i++)
        {
            pins[i] = Context.CloneSelf(Inputs[i]);
        }

        ComponentInputs clone = new ComponentInputs(ImmutableArray.Create(pins));
        return clone;
    }
}