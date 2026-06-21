using MiniOrm.Data;
using MiniOrm.Models;

public class AppDbContext : DbContext
{
    public DbSet<Product> Products {get; set; } = null!;    
    public DbSet<Order> Orders {get; set; } = null!;
    public AppDbContext(string connStr) : base(connStr) {}
}