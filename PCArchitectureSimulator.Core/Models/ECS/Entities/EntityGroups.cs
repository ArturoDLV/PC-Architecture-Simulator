namespace ECSEntities;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;

using Helpers;

internal sealed class EntityGroups : IDeepCloneable<EntityGroups>
{
    #region Entity Sets

    /*
        Adding, removing, or editing an entity set requires only to update this region.
        The rest of the class is designed to automatically handle any changes made here,
            as long as the new entity set follows the same pattern as the existing ones.
        The conditions to follow are:

        1. The entity set must be a HashSet<Entity> type.
        2. The entity set must be public and readonly.
        3. The entity set cannot be null/nullable and must be initialized by default.
        4. The entity set element type must be an Entity.

        Failure to follow these conditions will result in an InvalidProgramException being thrown,
            a compilation error, the entity set being ignored, or the methods failing.
    */

    public readonly HashSet<Entity> LogicDevices = new HashSet<Entity>();
    public readonly HashSet<Entity> Wires = new HashSet<Entity>();

    #endregion

    #region Implementation

    #region Static ini

    private static readonly ImmutableArray<FieldInfo> EntitySetFields;
    static EntityGroups()
    {
        EntitySetFields = typeof(EntityGroups).GetFields(BindingFlags.Public | BindingFlags.Instance)
        .Where
        (
            f =>
            f.IsInitOnly &&
            f.FieldType.IsGenericType &&
            f.FieldType.GetGenericTypeDefinition() == typeof(HashSet<>)
        )
        .ToImmutableArray();

        ValidateEntitySets();
    }

    private static void ValidateEntitySets()
    {
        foreach (FieldInfo entitySet in EntitySetFields)
        {
            Type entityType = entitySet.FieldType.GetGenericArguments()[0];

            if (entityType != typeof(Entity))
            {
                throw new InvalidProgramException("All entity sets must have an Entity type as their element type.");
            }

            bool implementsDeepCloneable = entityType.GetInterfaces().Any
            (
                i =>
                i.IsGenericType &&
                i.GetGenericTypeDefinition() == typeof(IDeepCloneable<>) &&
                i.GetGenericArguments()[0] == entityType
            );

            if (implementsDeepCloneable == false)
            {
                throw new InvalidProgramException("All entity set element types must implement IDeepCloneable<TSelf>.");
            }
        }
    }

    #endregion

    #region Instance ini

    private readonly ImmutableArray<HashSet<Entity>> EntitySets;
    public EntityGroups()
    {
        EntitySets = MakeEntitySetReferenceArray();
    }

    private ImmutableArray<HashSet<Entity>> MakeEntitySetReferenceArray()
    {
        HashSet<Entity>[] temp = new HashSet<Entity>[EntitySetFields.Length];

        for (int i = 0; i < EntitySetFields.Length; i++)
        {
            HashSet<Entity>? entitySet = (HashSet<Entity>?)EntitySetFields[i].GetValue(this);
            if (entitySet == null)
            {
                throw new InvalidProgramException("Entity set was not initialized.");
            }

            temp[i] = entitySet;
        }

        return ImmutableArray.Create(temp);
    }

    #endregion

    public EntityGroups CloneSelf(CloneContext Context)
    {
        EntityGroups clone = new EntityGroups();
        Context.Register(this, clone);

        for (int i = 0; i < EntitySets.Length; i++)
        {
            HashSet<Entity> originalSet = EntitySets[i];
            HashSet<Entity> cloneSet = clone.EntitySets[i];

            foreach (Entity originalEntity in originalSet)
            {
                Entity clonedEntity = Context.CloneSelf(originalEntity);
                cloneSet.Add(clonedEntity);
            }
        }

        return clone;
    }

    #endregion
}