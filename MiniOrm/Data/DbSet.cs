using Npgsql;

namespace MiniOrm.Data;

public class DbSet<T> where T : new()
{
    private readonly NpgsqlConnection _conn;
    private readonly EntityMetadata _meta;

    public DbSet(NpgsqlConnection connection)
    {
        _conn = connection;
        _meta = TypeMapper.GetMetadata<T>();
    }

    //INSERT
    public int Insert(T entity)
    {
        var cols = _meta.Columns;
        var colNames = string.Join(", ", cols.Select(c => c.ColumnName));
        var paramNames = string.Join(", ", cols.Select(c => "@" + c.ColumnName));

        var sql = $"INSERT INTO {_meta.TableName}({colNames}) VALUES ({paramNames}) RETURNING id";

        using var cmd = new NpgsqlCommand(sql, _conn);

        foreach( var col in cols)
        {
            var value = col.Property.GetValue(entity);
            cmd.Parameters.AddWithValue("@" + col.ColumnName, value ?? DBNull.Value);
        }

        var newId = (int)cmd.ExecuteScalar()!;
        _meta.PrimaryKey.Property.SetValue(entity, newId);
        return newId;
    }
    //Find by id
    public T? FindById(int id)
    {
        var sql = $"SELECT * FROM {_meta.TableName} WHERE id = @id";
        using var cmd = new NpgsqlCommand(sql, _conn);
        cmd.Parameters.AddWithValue("@id", id);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return default;

        return MapRow(reader);
    }

    // Get all
    public IEnumerable<T> GetAll()
    {
        var sql = $"SELECT * FROM {_meta.TableName}";
        using var cmd = new NpgsqlCommand(sql, _conn);
        using var reader = cmd.ExecuteReader();

        var results = new List<T>();
        while(reader.Read())
            results.Add(MapRow(reader));
        
        return results;
    }

    // Update
    public void Update(T entity)
    {
        var setClause = string.Join(", ", _meta.Columns.Select(c => $"{c.ColumnName} = @{c.ColumnName}"));
        var sql = $"UPDATE {_meta.TableName} SET {setClause} WHERE id = @id";

        using var cmd = new NpgsqlCommand(sql, _conn);
        cmd.Parameters.AddWithValue("@id", _meta.PrimaryKey.Property.GetValue(entity)!);

        foreach(var col in _meta.Columns)
        {
            var value = col.Property.GetValue(entity);
            cmd.Parameters.AddWithValue("@" + col.ColumnName, value ?? DBNull.Value);
        }
        cmd.ExecuteNonQuery();
    }

    // Delete
    public void Delete(int id)
    {
        var sql = $"DELETE FROM {_meta.TableName} WHERE id = @id";
        using var cmd = new NpgsqlCommand(sql, _conn);
        cmd.Parameters.AddWithValue("@id" , id);
        cmd.ExecuteNonQuery();
    }



    private T MapRow(NpgsqlDataReader reader)
    {
        var entity = new T();

        var pkVal = reader[_meta.PrimaryKey.ColumnName];
        _meta.PrimaryKey.Property.SetValue(entity, pkVal);

        foreach(var col in _meta.Columns)
        {
            var raw = reader[col.ColumnName];
            if(raw == DBNull.Value)
                col.Property.SetValue(entity, null);
            else 
                col.Property.SetValue(entity, raw);
        }
        return entity;
    }
}