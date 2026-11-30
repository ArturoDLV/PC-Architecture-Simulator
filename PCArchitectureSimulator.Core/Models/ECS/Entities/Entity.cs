namespace ECSEntities;

using Helpers;

internal readonly record struct Entity : IDeepCloneable<Entity>
{
    public readonly uint ID;

    public Entity(uint ID)
    {
        this.ID = ID;
    }
    
    public Entity CloneSelf(CloneContext Context)
    {
        return this;
    }
}