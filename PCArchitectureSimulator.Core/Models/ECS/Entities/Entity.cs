namespace ECSEntities;

using Helpers;

internal readonly record struct Entity : IDeepCloneable<Entity>
{
    public readonly uint ID;
    public readonly EntityType Type;

    public Entity(uint ID, EntityType Type)
    {
        this.ID = ID;
        this.Type = Type;
    }
    
    public Entity CloneSelf(CloneContext Context)
    {
        return this;
    }
}