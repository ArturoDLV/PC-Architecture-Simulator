using System.Collections.Immutable;
using DigitalLogicConcepts;

namespace ECSComponents
{

internal readonly record struct ComponentOutputs : IComponent<ComponentOutputs>
{
    public readonly ImmutableArray<Node> Outputs;
}

}