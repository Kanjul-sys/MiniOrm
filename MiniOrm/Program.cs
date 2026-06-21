using System.Runtime.Intrinsics.Arm;
using MiniOrm.Models;

var connStr = Environment.GetEnvironmentVariable("MINIORM_CONN")
        ?? throw new Exception("Set MINIORM_CONN environment variable.");

var db = new AppDbContext(connStr);
Console.WriteLine("Connected to database.");

// insert
var keyboard = new Product { Name = "Keyboard", Price = 89.99m, Discount = null, InStock = true};
int id = db.Products.Insert(keyboard);
Console.WriteLine($"Inserted product Id={id}, Discount={keyboard.Discount?.ToString() ?? "NULL"}" );

// find
var found = db.Products.FindById(id);
Console.WriteLine($"Found - {found!.Name}, Price = {found.Price}, Discount = {found.Discount?.ToString() ?? "NULL"}");


// update
found.Price = 79.99m;
found.Discount = 5.00m;
db.Products.Update(found);
Console.WriteLine($"Updated - Price = {found.Price}, Discount = {found.Discount?.ToString() ?? "NULL"}");

// getall
var all = db.Products.GetAll().ToList();
Console.WriteLine($"All products: {all.Count} found");

// delete

// db.Products.Delete(id);
// var remaining = db.Products.GetAll().ToList();
// Console.WriteLine($"Deleted Id={id}  — {remaining.Count} products remaining");

db.Dispose();