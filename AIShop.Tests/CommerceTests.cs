using AIShop.Data;
using AIShop.Models;
using AIShop.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;
namespace AIShop.Tests;
public class CommerceTests
{
    // File-backed test databases must release their native handle on Dispose (including on Windows).
    static ApplicationDbContext Context(string path) => new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(new SqliteConnectionStringBuilder { DataSource = path, DefaultTimeout = 5, Pooling = false }.ToString()).Options);
    static async Task<string> Seed(int stock = 5)
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db"); await using var db = Context(path); await db.Database.EnsureCreatedAsync();
        var cat = new Category { Name = "מחשבים ניידים" }; db.Categories.Add(cat); await db.SaveChangesAsync();
        db.Products.Add(new Product { Name = "מחשב עבודה", Description = "מחשב לעבודה", Specifications = "RAM: 16GB; SSD: 512GB", ImageUrl = "/images/product-placeholder.svg", CategoryId = cat.Id, StockQuantity = stock, Price = 100 }); await db.SaveChangesAsync(); return path;
    }
    static async Task<CheckoutAttempt> Quote(ApplicationDbContext db, string user, int quantity = 1)
    {
        if (!await db.Users.AnyAsync(u => u.Id == user)) { db.Users.Add(new Microsoft.AspNetCore.Identity.IdentityUser { Id = user, UserName = user }); await db.SaveChangesAsync(); }
        var product = await db.Products.SingleAsync(); var cart = new Cart { UserId = user, Items = [new CartItem { ProductId = product.Id, Quantity = quantity }] }; db.Carts.Add(cart); await db.SaveChangesAsync();
        return await new CheckoutService(db).QuoteAsync(cart, user);
    }
    [Fact]
    public async Task SuccessIsIdempotentAndHistorySurvivesRemoval()
    {
        var path = await Seed(); try
        {
            Guid id; int orderId; await using (var db = Context(path)) { var q = await Quote(db, "noa", 2); id = q.Id; orderId = (await new CheckoutService(db).ConfirmAsync(id, "noa", "success", CheckoutTestData.Form())).Id; }
            await using (var db = Context(path)) { var second = await new CheckoutService(db).ConfirmAsync(id, "noa", "success", CheckoutTestData.Form()); Assert.Equal(orderId, second.Id); Assert.Equal(3, (await db.Products.SingleAsync()).StockQuantity); Assert.Equal(1, await db.Orders.CountAsync()); Assert.Empty(await db.CartItems.ToListAsync()); var product = await db.Products.SingleAsync(); product.Name = "שם מעודכן"; product.Price = 200; product.IsDeleted = true; await db.SaveChangesAsync(); }
            await using (var db = Context(path)) { var item = await db.OrderItems.SingleAsync(); Assert.Equal("מחשב עבודה", item.ProductName); Assert.Equal(100, item.UnitPrice); }
        }
        finally { File.Delete(path); }
    }
    [Fact]
    public async Task FailureKeepsInventoryAndCart()
    {
        var path = await Seed(); try { await using var db = Context(path); var q = await Quote(db, "dana", 2); await Assert.ThrowsAsync<ShopException>(() => new CheckoutService(db).ConfirmAsync(q.Id, "dana", "failure", CheckoutTestData.Form())); db.ChangeTracker.Clear(); Assert.Equal(5, (await db.Products.SingleAsync()).StockQuantity); Assert.Equal(2, (await db.CartItems.SingleAsync()).Quantity); Assert.Empty(await db.Orders.ToListAsync()); Assert.Equal("Failed", (await db.CheckoutAttempts.SingleAsync()).State); } finally { File.Delete(path); }
    }
    [Fact]
    public async Task ChangedPriceOrHiddenProductRejectsCheckout()
    {
        var path = await Seed(); try
        {
            Guid id; await using (var db = Context(path)) { id = (await Quote(db, "yael")).Id; }
            await using (var db = Context(path)) { var p = await db.Products.SingleAsync(); p.Price = 101; await db.SaveChangesAsync(); }
            await using (var db = Context(path)) { await Assert.ThrowsAsync<ShopException>(() => new CheckoutService(db).ConfirmAsync(id, "yael", "success", CheckoutTestData.Form())); Assert.Empty(await db.Orders.ToListAsync()); Assert.Equal(5, (await db.Products.SingleAsync()).StockQuantity); }
        }
        finally { File.Delete(path); }
    }
    [Fact]
    public async Task TwoCustomersCanOnlyPurchaseLastUnitOnce()
    {
        var path = await Seed(1); try
        {
            Guid a, b; await using (var db = Context(path)) { a = (await Quote(db, "lior")).Id; b = (await Quote(db, "shira")).Id; }
            async Task<bool> Buy(Guid id, string user) { await using var db = Context(path); try { await new CheckoutService(db).ConfirmAsync(id, user, "success", CheckoutTestData.Form()); return true; } catch (ShopException) { return false; } }
            var results = await Task.WhenAll(Task.Run(() => Buy(a, "lior")), Task.Run(() => Buy(b, "shira")));
            Assert.Single(results, x => x); await using var check = Context(path); Assert.Equal(0, (await check.Products.SingleAsync()).StockQuantity); Assert.Equal(1, await check.Orders.CountAsync());
        }
        finally { File.Delete(path); }
    }
    [Fact] public async Task CheckoutBelongsToUser() { var path = await Seed(); try { await using var db = Context(path); var q = await Quote(db, "owner"); await Assert.ThrowsAsync<ShopException>(() => new CheckoutService(db).ConfirmAsync(q.Id, "other", "success", CheckoutTestData.Form())); Assert.Empty(await db.Orders.ToListAsync()); } finally { File.Delete(path); } }
    [Fact] public async Task DatabaseRejectsNegativeStock() { var path = await Seed(); try { await using var db = Context(path); (await db.Products.SingleAsync()).StockQuantity = -1; await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync()); } finally { File.Delete(path); } }
    [Fact]
    public async Task AiRejectsInvalidHiddenBudgetAndUnavailableIds()
    {
        var path = await Seed(); try
        {
            await using var db = Context(path); var p = await db.Products.SingleAsync(); var ai = new AiShoppingService(new HttpClient(), db, new ConfigurationBuilder().Build());
            Assert.Empty((await ai.ValidateAsync(new AiSelection { ProductIds = [99999] }, "מחשב")).Products);
            Assert.Empty((await ai.ValidateAsync(new AiSelection { ProductIds = [p.Id] }, "מחשב עד 50")).Products);
            p.IsHidden = true; await db.SaveChangesAsync(); Assert.Empty((await ai.ValidateAsync(new AiSelection { ProductIds = [p.Id] }, "מחשב")).Products);
            p.IsHidden = false; p.StockQuantity = 0; await db.SaveChangesAsync(); Assert.Empty((await ai.ValidateAsync(new AiSelection { ProductIds = [p.Id] }, "מחשב")).Products);
            Assert.Single((await ai.ValidateAsync(new AiSelection { Intent = "answer", ProductIds = [p.Id] }, "מה המלאי")).Products);
        }
        finally { File.Delete(path); }
    }
    [Fact] public async Task AiRejectsContradictoryRam() { var path = await Seed(); try { await using var db = Context(path); var p = await db.Products.SingleAsync(); var ai = new AiShoppingService(new HttpClient(), db, new ConfigurationBuilder().Build()); Assert.Empty((await ai.ValidateAsync(new AiSelection { ProductIds = [p.Id] }, "מחשב עם 32GB RAM")).Products); Assert.Single((await ai.ValidateAsync(new AiSelection { ProductIds = [p.Id] }, "מחשב עם 16GB RAM")).Products);Assert.Single((await ai.ValidateAsync(new AiSelection {ProductIds=[p.Id]},"מחשב עם אחסון 512GB וזיכרון 16GB")).Products); } finally { File.Delete(path); } }
    [Fact] public void DiscountDurationAndPriceAreValidated() { var f = new ProductForm { Price = 100, DiscountPrice = 90, DiscountStartUtc = DateTime.UtcNow, DiscountEndUtc = DateTime.UtcNow.AddDays(8) }; Assert.NotEmpty(f.Validate(new(f))); f.DiscountEndUtc = f.DiscountStartUtc!.Value.AddDays(7); Assert.Empty(f.Validate(new(f))); f.DiscountPrice = 110; Assert.NotEmpty(f.Validate(new(f))); }
}
public class AiTransportTests
{
    sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) => send(request);
    }
    [Fact]
    public async Task ExternalResponseOnlyUsesDatabaseProductValues()
    {
        using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync(); await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options); await db.Database.EnsureCreatedAsync();
        var cat = new Category { Name = "אוזניות" }; db.Categories.Add(cat); await db.SaveChangesAsync(); var product = new Product { Name = "אוזניות אלחוטיות", CategoryId = cat.Id, Description = "למוזיקה", Specifications = "Bluetooth: 5.3", ImageUrl = "/images/product-placeholder.svg", Price = 299, StockQuantity = 3 }; db.Products.Add(product); await db.SaveChangesAsync();
        var handler = new Handler(async request => { Assert.Equal(HttpMethod.Post, request.Method); Assert.Equal("server-test-key", request.Headers.GetValues("x-goog-api-key").Single()); Assert.Contains("generativelanguage.googleapis.com", request.RequestUri!.Host); var content = await request.Content!.ReadAsStringAsync(); Assert.Contains("catalog", content); string text = System.Text.Json.JsonSerializer.Serialize(new { intent = "recommend", productIds = new[] { product.Id, 999999 }, price = 1 }); return new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = System.Net.Http.Json.JsonContent.Create(new { candidates = new[] { new { content = new { parts = new[] { new { text } } } } } }) }; });
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { { "AI:ApiKey", "server-test-key" } }).Build(); var ai = new AiShoppingService(new HttpClient(handler), db, config); var reply = await ai.AskAsync("אוזניות עד 400", false, default); var selected = Assert.Single(reply.Products); Assert.Equal(299, selected.Price); Assert.Equal(3, selected.Stock); Assert.DoesNotContain("server-test-key", System.Text.Json.JsonSerializer.Serialize(reply));
    }
}
