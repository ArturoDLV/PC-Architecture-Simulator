namespace Helpers
{

/// <summary>
/// An interface for defining an object that should implement a way to make a deep copy of itself.
/// </summary>
public interface IDeepCloneable<TSelf> where TSelf : IDeepCloneable<TSelf>
{
    /// <summary>
    /// Make a deep copy of the accessed object that uses cloning context for reference types that can be shared.
    /// </summary>
    /// <param name="Context">The cloning context for referenced types that can be shared.</param>
    /// <returns>The new cloned object.</returns>
    public TSelf CloneSelf(CloneContext Context);
}

}