namespace MiniOrm.Attributes;
[AttributeUsage(AttributeTargets.Property)]
public class PrimaryKeyAttribute : Attribute
{
    public string? Name { get; } 
    public PrimaryKeyAttribute()
    {
        Name = null;
    }

    public PrimaryKeyAttribute(string name)
    {
        Name = name;
    }
}