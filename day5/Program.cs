using System.Security.Policy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using var db = new AppDbContext();
await db.Database.OpenConnectionAsync();
await db.Database.EnsureCreatedAsync();

// Seed 5 orders with 2 items each
for (int i = 1; i <= 5; i++)
{
    db.Orders.Add(new Order
    {
        CustomerName = $"User {i}",
        Items =
        [
            new OrderItem { ProductName = $"Item A-{i}", Price = 10 * i },
            new OrderItem { ProductName = $"Item B-{i}", Price = 20 * i }
        ]
    });
}
await db.SaveChangesAsync();

// 1. Reproduce N+1 (Lazy Loading)
db.ChangeTracker.Clear();
db.QueryCount = 0;
Console.WriteLine("=== 1. REPRODUCING N+1 ===");
var orders = await db.Orders.ToListAsync();
foreach (var order in orders)
{
    Console.WriteLine($"{order.CustomerName}: {order.Items.Count} items");
}
Console.WriteLine($"Total SELECT queries: {db.QueryCount}\n");

// 2. Fix A: DTO Projection (Select)
db.ChangeTracker.Clear();
db.QueryCount = 0;
Console.WriteLine("=== 2. FIX A: PROJECTION (.Select) ===");
var summaries = await db.Orders
    .Select(o => new { o.CustomerName, ItemCount = o.Items.Count })
    .ToListAsync();
foreach (var s in summaries)
{
    Console.WriteLine($"{s.CustomerName}: {s.ItemCount} items");
}
Console.WriteLine($"Total SELECT queries: {db.QueryCount}\n");

// 3. Fix B: Eager Loading (.Include + .AsNoTracking)
db.ChangeTracker.Clear();
db.QueryCount = 0;
Console.WriteLine("=== 3. FIX B: EAGER LOADING (.Include) ===");
var eagerOrders = await db.Orders
    .AsNoTracking()
    .Include(o => o.Items)
    .ToListAsync();
foreach (var order in eagerOrders)
{
    Console.WriteLine($"{order.CustomerName}: {order.Items.Count} items");
}
Console.WriteLine($"Total SELECT queries: {db.QueryCount}");

public class Order
{
    public int Id {get; set;}
    public string CustomerName {get; set; } = string.Empty;
    public virtual List<OrderItem> Items {get; set;} = [];
}

public class OrderItem
{
    public int Id {get; set;}
    public string ProductName {get; set;} = string.Empty;
    public decimal Price {get; set;}
    public int OrderId {get; set;}
    public virtual Order Order {get; set;} = null!;
}

class AppDbContext : DbContext
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public int QueryCount {get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlite("Data Source=memory:")
        .UseLazyLoadingProxies()
        .LogTo(sql =>
        {
            if (sql.Contains("SELECT", StringComparison.OrdinalIgnoreCase))
            {
                QueryCount++;
                Console.WriteLine($"[SQL #{QueryCount}] {sql.Trim()}");
            }
        }, LogLevel.Information);
    }
}