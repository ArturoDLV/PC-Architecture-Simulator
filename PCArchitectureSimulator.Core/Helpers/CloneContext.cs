namespace Helpers;

using System;
using System.Collections.Generic;

/// <summary>
/// Context for cloning operations. Provides a way to maintain sharing references in a clone.
/// </summary>
public sealed class CloneContext
{
    private readonly Dictionary<object, object> AlreadyClonedObjects = new Dictionary<object, object>(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Clones an object, checking first if it was already cloned within the cloning context, in which case returns that instead.
    /// </summary>
    /// <typeparam name="T">The object's type.</typeparam>
    /// <param name="Original">Original object instance to be cloned.</param>
    /// <returns>The cloned object instance.</returns>
    /// <exception cref="InvalidOperationException">Fails if the object does not implement a valid cloning method.</exception>
    public T CloneSelf<T>(T Original) where T : IDeepCloneable<T>
    {
        ArgumentNullException.ThrowIfNull(Original);

        if (Original.GetType().IsValueType == true)
        {
            return Original.CloneSelf(this);
        }

        if (AlreadyClonedObjects.TryGetValue(Original, out object? existing) == true)
        {
            return (T)existing;
        }

        T clone = Original.CloneSelf(this);

        if (AlreadyClonedObjects.TryGetValue(Original, out object? registered) == false ||
        ReferenceEquals(clone, registered) == false)
        {
            throw new InvalidOperationException("CloneSelf() did not correctly register its clone.");
        }

        return clone;
    }

    /// <summary>
    /// Registers an object in the cloning context.
    /// </summary>
    /// <typeparam name="T">The object's type.</typeparam>
    /// <param name="Original">The reference object to be cloned.</param>
    /// <param name="Clone">The new clone.</param>
    /// <exception cref="InvalidOperationException">Fails if the object was already registered.</exception>
    public void Register<T>(T Original, T Clone) where T : class, IDeepCloneable<T>
    {
        if (AlreadyClonedObjects.ContainsKey(Original) == true)
        {
            throw new InvalidOperationException("Object has already been registered.");
        }

        AlreadyClonedObjects.Add(Original, Clone);
    }
}