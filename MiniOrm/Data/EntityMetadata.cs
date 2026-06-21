using System.Reflection;

namespace MiniOrm.Data;

public class ColumnInfo
{
    public string ColumnName { get; set; } = "";
    public PropertyInfo Property { get; set; } = null!;
    public bool IsNullable { get; set; }
    public string PostgresType { get; set; } = "";
}


public class EntityMetadata
{
    public string TableName { get; set; } = "";
    public ColumnInfo PrimaryKey { get; set; } = null!;
    public List<ColumnInfo> Columns { get; set; } = new();
}