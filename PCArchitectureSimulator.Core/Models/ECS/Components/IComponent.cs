namespace ECSComponents;

using Helpers;

internal interface IComponent<TSelf> : IDeepCloneable<TSelf> where TSelf : IComponent<TSelf>
{
}