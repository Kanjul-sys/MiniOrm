using Npgsql;

namespace MiniOrm.Data;

public abstract class DbContext : IDisposable
{
    private readonly NpgsqlConnection _connection;
    protected DbContext(string connectionString)
    {
        _connection = new NpgsqlConnection(connectionString);
        _connection.Open();
        InitializeDbSets();
    }

    private void InitializeDbSets()
    {
        var props = GetType().GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        foreach (var prop in props)
        {
            if(!prop.PropertyType.IsGenericType) continue;
            if(prop.PropertyType.GetGenericTypeDefinition() != typeof(DbSet<>)) continue;

            var entityType = prop.PropertyType.GetGenericArguments()[0];

            var dbSetInstance = Activator.CreateInstance(typeof(DbSet<>).MakeGenericType(entityType),_connection);
            prop.SetValue(this, dbSetInstance);
        }
    }

    public void Dispose()
    {
        _connection.Close();
        _connection.Dispose();
    }
}

// internal class DbSet<T>
// {
// }