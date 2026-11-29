using System.Collections.Immutable;
using DigitalLogicConcepts;

namespace ECSComponents
{

internal readonly record struct ComponentInputs : IComponent<ComponentInputs>
{
    public readonly ImmutableArray<Node> Inputs;
}

}