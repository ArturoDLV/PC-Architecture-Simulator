using Helpers;

namespace ECSComponents
{

internal interface IComponent<TSelf> : IDeepCloneable<TSelf> where TSelf : IComponent<TSelf>
{
}

}