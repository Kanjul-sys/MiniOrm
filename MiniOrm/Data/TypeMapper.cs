using System.Reflection;
using MiniOrm.Attributes;

namespace MiniOrm.Data;

public static class TypeMapper
{
    public static EntityMetadata GetMetadata<T> ()
    {
        var type = typeof(T);
        var meta = new EntityMetadata();

        var tableAttr  = type.GetCustomAttribute<TableAttribute>() ?? throw new Exception($"[Table] attribute is missing on {type.Name}");
        meta.TableName = tableAttr.Name;

        foreach(var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var pkAttr = prop.GetCustomAttribute<PrimaryKeyAttribute>();
            var colAttr = prop.GetCustomAttribute<ColumnAttribute>();

            if(pkAttr != null)
            {
                meta.PrimaryKey = new ColumnInfo
                {
                    ColumnName = pkAttr.Name ?? prop.Name.ToLowerInvariant(),
                    Property = prop,
                    IsNullable = false,
                    PostgresType = "SERIAL"
                };
            }

            else if(colAttr != null)
            {
                meta.Columns.Add(new ColumnInfo
                {
                    ColumnName = colAttr.Name,
                    Property = prop,
                    IsNullable = IsNullableType(prop),
                    PostgresType = GetPostgresType(prop.PropertyType)  
                });  
            }
        }
        return meta;
    }

    private static bool IsNullableType(PropertyInfo prop)
    {           
        // if(Nullable.GetUnderlyingType(type) != null) return true;
        // if(type == typeof(string)) return true;
        // return false;

        var type = prop.PropertyType;
        if(Nullable.GetUnderlyingType(type) != null) return true;

        var context = new NullabilityInfoContext();
        var nullabilityInfo = context.Create(prop);

        if(nullabilityInfo.WriteState == NullabilityState.Nullable)
        {
            return true;
        }
        return false;
    }

    public static string GetPostgresType(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type) ?? type;

        return underlying switch
        {
            _ when underlying == typeof(int) => "INTEGER",
            _ when underlying == typeof(long) => "BIGINT",
            _ when underlying == typeof(float) => "REAL",
            _ when underlying == typeof(double) => "DOUBLE PRECISON",
            _ when underlying == typeof(decimal) => "NUMERIC",
            _ when underlying == typeof(bool) => "BOOLEAN",
            _ when underlying == typeof(DateTime) => "TIMESTAMP",
            _ when underlying == typeof(Guid) => "UUID",
            _ when underlying == typeof(string) => "TEXT",
            _ => throw new Exception($"Unsupported type : {underlying.Name}")
        };
    }
}