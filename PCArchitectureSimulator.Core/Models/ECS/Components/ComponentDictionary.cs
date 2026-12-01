namespace ECSComponents;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Collections;
using System.Collections.Immutable;
using System.Reflection;

using Helpers;

internal sealed class ComponentDictionary : IDeepCloneable<ComponentDictionary>
{
    #region Components

    /*
        Adding, removing, or editing a component dictionary requires only to update this region.
        The rest of the class is designed to automatically handle any changes made here,
            as long as the new component dictionary follows the same pattern as the existing ones.
        The conditions to follow are:

        1. The dictionary must be public and readonly.
        2. The dictionary cannot be null/nullable and must be initialized by default.
        3. The dictionary must have a 'uint' type key (ID).
        4. The dictionary value type must be a reference type or a struct.
        5. The dictionary value type must implement the interface IComponent<>.

        Failure to follow any of these conditions will result in either an InvalidProgramException
            being thrown at runtime, a compilation error, the dictionary being ignored, or methods failing.
    */

    public readonly Dictionary<uint, ComponentDelay> TransmissionDelay = new Dictionary<uint, ComponentDelay>();
    public readonly Dictionary<uint, ComponentDelay> RiseFallDelay = new Dictionary<uint, ComponentDelay>();
    public readonly Dictionary<uint, ComponentInputs> InputNodes = new Dictionary<uint, ComponentInputs>();
    public readonly Dictionary<uint, ComponentOutputs> OutputPins = new Dictionary<uint, ComponentOutputs>();
    public readonly Dictionary<uint, ComponentLogic> Logic = new Dictionary<uint, ComponentLogic>();

    #endregion

    #region Implementation

    #region Static ini

    private static readonly ImmutableArray<FieldInfo> Dictionaries;
    static ComponentDictionary()
    {
        Dictionaries = typeof(ComponentDictionary).GetFields(BindingFlags.Public | BindingFlags.Instance)
        .Where
        (
            f =>
            f.IsInitOnly &&
            f.FieldType.IsGenericType &&
            f.FieldType.GetGenericTypeDefinition() == typeof(Dictionary<,>)
        )
        .ToImmutableArray();

        ValidateComponents();
    }

    private static void ValidateComponents()
    {
        foreach (FieldInfo dictionary in Dictionaries)
        {
            Type dictionaryType = dictionary.FieldType;

            Type keyType = dictionaryType.GetGenericArguments()[0];
            Type valueType = dictionaryType.GetGenericArguments()[1];

            if (keyType != typeof(uint))
            {
                throw new InvalidProgramException("All component dictionaries must have a uint type key.");
            }

            bool implementsComponent = valueType.GetInterfaces().Any
            (
                i =>
                i.IsGenericType &&
                i.GetGenericTypeDefinition() == typeof(IComponent<>) &&
                i.GetGenericArguments()[0] == valueType
            );

            if (implementsComponent == false)
            {
                throw new InvalidProgramException("All component dictionaries value type must implement IComponent<>.");
            }
        }
    }

    #endregion

    #region Instance ini

    private readonly ImmutableArray<IDictionary> Components;
    public ComponentDictionary()
    {
        Components = MakeComponentsReferenceArray();
    }

    private ImmutableArray<IDictionary> MakeComponentsReferenceArray()
    {
        IDictionary[] temp = new IDictionary[Dictionaries.Length];

        for (int i = 0; i < Dictionaries.Length; i++)
        {
            IDictionary? element = (IDictionary?)Dictionaries[i].GetValue(this);
            if (element == null)
            {
                throw new InvalidProgramException("Component dictionary was not initialized.");
            }

            temp[i] = element;
        }

        return ImmutableArray.Create(temp);
    }

    #endregion

    public ComponentDictionary CloneSelf(CloneContext Context)
    {
        ComponentDictionary clone = new ComponentDictionary();
        Context.Register(this, clone);

        for (int i = 0; i < Components.Length; i++)
        {
            IDictionary originalComponent = Components[i];
            IDictionary cloneComponent = clone.Components[i];

            foreach (DictionaryEntry entry in originalComponent)
            {
                uint ID = (uint)entry.Key;
                object? original = entry.Value;

                if (original == null)
                {
                    // // Unreachable code, but added for completeness
                    throw new InvalidProgramException("Value was null.");
                }

                object? copy = Context.CloneSelf((dynamic)original);
                if (copy == null)
                {
                    throw new InvalidProgramException("Cloning method returned a null reference.");
                }

                cloneComponent.Add(ID, copy);
            }
        }

        return clone;
    }

    #endregion
}