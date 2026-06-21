using System.Security.Cryptography.X509Certificates;
using MiniOrm.Data;
using Npgsql;

namespace MiniOrm.Migrations.Commands;
public class MigrationRunner
{
    private readonly string _connStr;
    private readonly List<EntityMetadata> _entities;
    private readonly string _migrationsDir;

    public MigrationRunner(string connStr, List<EntityMetadata> entities, string migrationsDir)
    {
        _connStr = connStr;
        _entities = entities;
        _migrationsDir = migrationsDir;
        Directory.CreateDirectory(migrationsDir);   
    }

    // Generating a .sql file with up/down sections
    public void Add(string name)
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var fileName = $"{timestamp}_{name}.sql";
        var filepath = Path.Combine(_migrationsDir, fileName);

        var upSql =  new System.Text.StringBuilder();
        var downSql = new System.Text.StringBuilder();

        foreach(var meta in _entities)
        {
            // -- up (create table)
            upSql.AppendLine($"CREATE TABLE IF NOT EXISTS {meta.TableName} (");
            upSql.AppendLine($" {meta.PrimaryKey.ColumnName} SERIAL PRIMARY KEY,");

            for(int i = 0; i < meta.Columns.Count; i++)
            {
                var col = meta.Columns[i];
                var nullable = col.IsNullable ? "NULL" : "NOT NULL";
                var comma = i < meta.Columns.Count - 1 ? ",": "";
                upSql.AppendLine($" {col.ColumnName} {col.PostgresType} {nullable}{comma}");
            }
            upSql.AppendLine(");");
            upSql.AppendLine();

            // -- down 
            downSql.AppendLine($"DROP TABLE IF EXISTS {meta.TableName};");
        }
        var content =$"-- up\n{upSql}\n-- down\n{downSql}";
        File.WriteAllText(filepath, content);
        Console.WriteLine($"Created migration: {fileName}");
    }     

    // applying all pending migrations
    public void Apply()
    {
        EnsureMigrationsTable();
        var applied = GetAppliedMigrations();
        var files = GetMigrationFiles();

        var pending = files.Where(f => !applied.Contains(Path.GetFileName(f))).OrderBy(f => f).ToList();
        if(!pending.Any()) {Console.WriteLine("No pending Migrations."); return;}

        using var conn = new NpgsqlConnection(_connStr);
        conn.Open();

        foreach(var file in pending)
        {
            var content = File.ReadAllText(file);
            var upSql = ExtractSection(content, "up");

            using var cmd = new NpgsqlCommand(upSql, conn);
            cmd.ExecuteNonQuery();
        
            using var record = new NpgsqlCommand( 
                "INSERT INTO __migrations (name, applied_at) VALUES (@name, @at)", conn);

            record.Parameters.AddWithValue("@name", Path.GetFileName(file));
            record.Parameters.AddWithValue("@at", DateTime.UtcNow);
            record.ExecuteNonQuery();

            Console.WriteLine($"Applied: {Path.GetFileName(file)}");
        }
    }

    //showing list of applied and pending
    public void List()
    {
        EnsureMigrationsTable();
        var applied = GetAppliedMigrations();
        var files = GetMigrationFiles();

        foreach(var file in files.OrderBy(f => f))
        {
            var name = Path.GetFileName(file);
            var status = applied.Contains(name) ? "[applied]" : "[pending]";
            Console.WriteLine($"{status} {name}");
        }
    }

    //rollback
    public void Rollback()
    {
        EnsureMigrationsTable();

        using var conn = new NpgsqlConnection(_connStr);
        conn.Open();
        //finding recent migration
        using var findCmd = new NpgsqlCommand( 
            "SELECT name FROM __migrations ORDER BY applied_at DESC LIMIT 1", conn);
        var lastName = findCmd.ExecuteScalar() as string;    
        if(lastName == null) { Console.WriteLine("Nothing to Rollback."); return;}

        var filepath = Path.Combine(_migrationsDir, lastName);
        if (!File.Exists(filepath))
        {
            Console.WriteLine($"File not found: {lastName}");
            return;
        }
        var content = File.ReadAllText(filepath);
        var downSql = ExtractSection(content, "down");

        using var transaction = conn.BeginTransaction();

        try
        {
            using var downCmd = new NpgsqlCommand(downSql, conn, transaction);
            downCmd.ExecuteNonQuery();

            using var deleteRecord = new NpgsqlCommand(
                "DELETE FROM __migration WHERE name = @name", conn, transaction);
            deleteRecord.Parameters.AddWithValue("@name", lastName);
            deleteRecord.ExecuteNonQuery();

            transaction.Commit();
            Console.WriteLine($"Rolledback : {lastName}");
        }
        catch(Exception ex)
        {
            transaction.Rollback();
            Console.WriteLine($"Rollback failed! Changes reverted. Error: {ex.Message}");
            throw;
        }

    }

    private void EnsureMigrationsTable()
    {
        using var conn = new NpgsqlConnection(_connStr);
        conn.Open();
        using var cmd = new NpgsqlCommand(@"
        CREATE TABLE IF NOT EXISTS __migrations (
            id SERIAL PRIMARY KEY,
            name TEXT NOT NULL,
            applied_at TIMESTAMP NOT NULL
        );", conn);
        cmd.ExecuteNonQuery();
    }  

    private HashSet<string> GetAppliedMigrations()
    {
        var result = new HashSet<string>();
        using var conn = new NpgsqlConnection(_connStr);
        conn.Open();
        using var cmd = new NpgsqlCommand("SELECT name FROM __migrations", conn);
        using var reader = cmd.ExecuteReader();
        while(reader.Read())
            result.Add(reader.GetString(0));
        return result;
    }

    private List<string> GetMigrationFiles() =>
        Directory.GetFiles(_migrationsDir, "*.sql").ToList();

    
    private static string ExtractSection(string content, string section)
    {
        var lines = content.Split(new[] { '\r', '\n' },
    StringSplitOptions.RemoveEmptyEntries);
        bool inSection = false;
        var result = new System.Text.StringBuilder();

        foreach(var line in lines)
        {
            if(line.Trim() == $"-- {section}") {inSection = true; continue;}
            if(line.Trim().StartsWith("--") && inSection) break;
            if(inSection) result.AppendLine(line);
        }
        return result.ToString().Trim();
    }
}