namespace Helpers;

/// <summary>
/// An interface for defining an object that should implement a way to make a deep copy of itself.
/// </summary>
public interface IDeepCloneable<TSelf> where TSelf : IDeepCloneable<TSelf>
{
    /// <summary>
    /// Make a deep copy of the accessed object that uses cloning context for reference types that can be shared.
    /// Remember to implement this method in a way that it creates a new instance of the object and
    ///     copies all the values from the current instance to the new one,
    ///     including any referenced objects that should also be cloned.
    /// For reference types first register the new cloned referenced object in the cloning context
    ///     and then use its cloning directive, so that if the same reference is encountered again,
    ///     it can be reused from the context instead of creating a new instance.
    /// </summary>
    /// <param name="Context">The cloning context for referenced types that can be shared.</param>
    /// <returns>The new cloned object.</returns>
    public TSelf CloneSelf(CloneContext Context);
}