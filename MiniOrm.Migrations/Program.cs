using MiniOrm.Data;
using MiniOrm.Models;
using MiniOrm.Migrations.Commands;

var connStr = Environment.GetEnvironmentVariable("MINIORM_CONN") 
        ?? throw new Exception ("Set MINIORM_CONN environment variable first.");

var entities = new List<EntityMetadata>
{
    TypeMapper.GetMetadata<Product>(), 
    TypeMapper.GetMetadata<Order>(), 
};

var runner = new MigrationRunner(connStr, entities, "Migrations");

if( args.Length < 2 || args[0] != "migrations")
{
    System.Console.WriteLine("Usage: dotnet run -- migrations <add <Name>|apply|list|rollback");
    return;
}


switch(args[1])
{
    case "add" when args.Length >= 3:
    
        runner.Add(args[2]);
        break;
    case "apply":
        runner.Apply();
        break;
    case "list":
        runner.List();
        break;
    case "rollback":
        runner.Rollback();
        break;
    default:
        Console.WriteLine("Unknown Command");
        break;
}

