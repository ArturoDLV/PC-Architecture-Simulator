namespace ECSComponents;

using System;
using System.Collections.Immutable;

using DigitalLogicConcepts;
using Helpers;

internal readonly record struct ComponentInputs : IComponent<ComponentInputs>
{
    public readonly ImmutableArray<InputPin> Inputs;
    /// <summary>
    /// Picoseconds of delay between the input signal and the output signal of the component.
    /// </summary>
    public readonly uint InternalDelay;
    
    public ComponentInputs(ImmutableArray<InputPin> Inputs, uint InternalDelay = 1)
    {
        if (Inputs.IsDefault)
        {
            throw new ArgumentException("Inputs array cannot be default.", nameof(Inputs));
        }

        if (Inputs.Length == 0)
        {
            throw new ArgumentException("Inputs array cannot be empty.", nameof(Inputs));
        }

        if (InternalDelay == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(InternalDelay), "Internal delay cannot be zero.");
        }

        this.Inputs = Inputs;
        this.InternalDelay = InternalDelay;
    }

    public ComponentInputs CloneSelf(CloneContext Context)
    {
        InputPin[] pins = new InputPin[Inputs.Length];

        for (int i = 0; i < Inputs.Length; i++)
        {
            pins[i] = Context.CloneSelf(Inputs[i]);
        }

        ComponentInputs clone = new ComponentInputs(ImmutableArray.Create(pins), this.InternalDelay);
        return clone;
    }
}