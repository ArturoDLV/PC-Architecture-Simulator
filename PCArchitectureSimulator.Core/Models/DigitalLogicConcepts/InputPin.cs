namespace DigitalLogicConcepts;

using System;

using Helpers;

internal sealed class InputPin : IDeepCloneable<InputPin>
{
    public Node? SourceNode {get; private set;}
    /// <summary>
    /// Picofarads of capacitance that the input pin presents to the source node.
    /// This affects the charging and discharging time of the source node.
    /// </summary>
    public readonly uint? InputCapacitance;

    public InputPin(Node SourceNode, uint? InputCapacitance)
    {
        ArgumentNullException.ThrowIfNull(SourceNode);

        if (InputCapacitance == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(InputCapacitance), "Input capacitance cannot be zero.");
        }

        this.SourceNode = SourceNode;
        this.InputCapacitance = InputCapacitance;
    }

    private InputPin(InputPin Other)
    {
        ArgumentNullException.ThrowIfNull(Other);
        
        this.SourceNode = null;
        this.InputCapacitance = Other.InputCapacitance;
    }

    public InputPin CloneSelf(CloneContext Context)
    {
        InputPin clone = new InputPin(this);
        Context.Register(this, clone);
        
        if (SourceNode is null)
        {
            throw new InvalidOperationException("Cannot clone an InputPin with a null SourceNode.");
        }

        clone.SourceNode = Context.CloneSelf(SourceNode);
        return clone;
    }
}