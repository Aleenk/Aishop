using AIShop.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace AIShop.Data;
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<StoreFulfillmentSettings> StoreFulfillmentSettings => Set<StoreFulfillmentSettings>();
    public DbSet<CheckoutAttempt> CheckoutAttempts => Set<CheckoutAttempt>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<Product>().HasOne(p => p.Category).WithMany().HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Product>().Property(p => p.StockQuantity).IsConcurrencyToken();
        b.Entity<Cart>().HasOne<Microsoft.AspNetCore.Identity.IdentityUser>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Order>().HasOne<Microsoft.AspNetCore.Identity.IdentityUser>().WithMany().HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<CheckoutAttempt>().HasOne<Microsoft.AspNetCore.Identity.IdentityUser>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Product>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_Product_Stock", "[StockQuantity] >= 0");
            t.HasCheckConstraint("CK_Product_Price", "[Price] > 0");
            string duration = Database.IsSqlite() ? "(julianday([DiscountEndUtc])-julianday([DiscountStartUtc])) <= 7" : "DATEDIFF_BIG(SECOND,[DiscountStartUtc],[DiscountEndUtc]) <= 604800";
            t.HasCheckConstraint("CK_Product_Discount", "([DiscountPrice] IS NULL AND [DiscountStartUtc] IS NULL AND [DiscountEndUtc] IS NULL) OR ([DiscountPrice] IS NOT NULL AND [DiscountStartUtc] IS NOT NULL AND [DiscountEndUtc] IS NOT NULL AND [DiscountPrice] > 0 AND [DiscountPrice] < [Price] AND [DiscountEndUtc] > [DiscountStartUtc] AND " + duration + ")");
        });
        b.Entity<Cart>().HasIndex(c => c.UserId).IsUnique().HasFilter("[UserId] IS NOT NULL");
        b.Entity<Cart>().HasIndex(c => c.GuestToken).IsUnique().HasFilter("[GuestToken] IS NOT NULL");
        b.Entity<Cart>().HasMany(c => c.Items).WithOne().HasForeignKey(i => i.CartId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<CartItem>().HasIndex(i => new { i.CartId, i.ProductId }).IsUnique();
        b.Entity<CartItem>().HasOne(i => i.Product).WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<CartItem>().ToTable(t => t.HasCheckConstraint("CK_CartItem_Quantity", "[Quantity] BETWEEN 1 AND 999"));
        b.Entity<Order>().HasIndex(o => o.CheckoutId).IsUnique();
        b.Entity<Order>().HasIndex(o=>new{o.UserId,o.CustomerOrderNumber}).IsUnique().HasFilter("[CustomerOrderNumber] IS NOT NULL");
        b.Entity<Order>().HasMany(o => o.Items).WithOne().HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<OrderItem>().HasOne<Product>().WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<CheckoutAttempt>().HasOne<Cart>().WithMany().HasForeignKey(a => a.CartId).OnDelete(DeleteBehavior.Restrict);
    }
}
