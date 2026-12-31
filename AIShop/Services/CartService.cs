using System.Security.Claims;
using AIShop.Data;
using AIShop.Models;
using Microsoft.EntityFrameworkCore;
namespace AIShop.Services;
public class ShopException(string message) : Exception(message);
public class CartService(ApplicationDbContext db, IHttpContextAccessor accessor)
{
    public string? UserId => accessor.HttpContext!.User.FindFirstValue(ClaimTypes.NameIdentifier);
    string GuestToken
    {
        get
        {
            var session = accessor.HttpContext!.Session;
            var token = session.GetString("CartToken");
            if (token == null) { token = Guid.NewGuid().ToString("N"); session.SetString("CartToken", token); }
            return token;
        }
    }
    public async Task<Cart> GetAsync()
    {
        var uid = UserId; var token = GuestToken;
        var cart = await db.Carts.Include(c => c.Items).ThenInclude(i => i.Product).ThenInclude(p=>p.Category).FirstOrDefaultAsync(c => uid != null ? c.UserId == uid : c.GuestToken == token);
        if (cart != null) return cart;
        cart = new Cart { UserId = uid, GuestToken = uid == null ? token : null }; db.Carts.Add(cart); await db.SaveChangesAsync(); return cart;
    }
    public async Task MergeGuestAsync(string uid)
    {
        var token = GuestToken;
        var guest = await db.Carts.Include(c => c.Items).ThenInclude(i => i.Product).ThenInclude(p=>p.Category).FirstOrDefaultAsync(c => c.GuestToken == token);
        if (guest == null) return;
        var target = await db.Carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.UserId == uid);
        if (target == null) { guest.UserId = uid; guest.GuestToken = null; guest.Revision++; }
        else
        {
            foreach (var item in guest.Items.Where(i => !i.Product.IsHidden && !i.Product.IsDeleted && i.Product.StockQuantity > 0))
            {
                var existing = target.Items.FirstOrDefault(i => i.ProductId == item.ProductId);
                var quantity = Math.Min(999, Math.Min(item.Product.StockQuantity, item.Quantity + (existing?.Quantity ?? 0)));
                if (existing != null) existing.Quantity = quantity;
                else target.Items.Add(new CartItem { ProductId = item.ProductId, Quantity = quantity });
            }
            // Attempts may reference guest cart, so preserve its empty shell.
            db.CartItems.RemoveRange(guest.Items); guest.GuestToken = null; guest.Revision++; target.Revision++;
        }
        await db.SaveChangesAsync();
    }
    public async Task ChangeAsync(int productId, int quantity, bool add = false)
    {
        if (quantity < 0 || quantity > 999 || (add && quantity == 0)) throw new ShopException("הכמות חייבת להיות בין 1 ל־999 (אפס להסרה).");
        var cart = await GetAsync(); var line = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        if (quantity == 0) { if (line != null) db.CartItems.Remove(line); }
        else
        {
            var product = await db.Products.FindAsync(productId);
            int total = quantity + (add ? (line?.Quantity ?? 0) : 0);
            if (product == null || product.IsHidden || product.IsDeleted || product.StockQuantity < total || total > 999) throw new ShopException("המוצר אינו זמין בכמות המבוקשת. בדקי את המלאי בקטלוג.");
            if (line == null) cart.Items.Add(new CartItem { ProductId = productId, Quantity = total }); else line.Quantity = total;
        }
        cart.Revision++;
        try { await db.SaveChangesAsync(); } catch (DbUpdateConcurrencyException) { throw new ShopException("העגלה השתנתה בחלון אחר. רענני ונסי שוב."); }
    }
}
