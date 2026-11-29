using Helpers;

namespace DigitalLogicConcepts
{

internal sealed class Node(LogicState InitialState = LogicState.HighImpedance) : IDeepCloneable<Node>
{
    public LogicState State = InitialState;
    public Node CloneSelf(CloneContext Context)
    {
        Node clone = new Node(State);
        Context.Register(this, clone);
        return clone;
    }
}

}