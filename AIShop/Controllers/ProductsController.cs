using AIShop.Data;
using AIShop.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace AIShop.Controllers;
public class ProductsController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(CatalogFilter f)
    {
        if (f.Min > f.Max) ModelState.AddModelError("", "מחיר המינימום גדול ממחיר המקסימום.");
        var query = db.Products.AsNoTracking().Include(p => p.Category).Where(p => !p.IsHidden && !p.IsDeleted);
        if (!string.IsNullOrWhiteSpace(f.Q)) { var q = f.Q.Trim(); query = query.Where(p => p.Name.Contains(q) || p.Description.Contains(q) || p.Specifications.Contains(q) || p.Category!.Name.Contains(q)); }
        if (f.CategoryId.HasValue) query = query.Where(p => p.CategoryId == f.CategoryId);
        if (f.InStock) query = query.Where(p => p.StockQuantity > 0);
        var products = await query.ToListAsync(); var now = DateTime.UtcNow;
        if (ModelState.IsValid)
        {
            if (f.Min.HasValue) products = products.Where(p => p.CurrentPrice(now) >= f.Min).ToList();
            if (f.Max.HasValue) products = products.Where(p => p.CurrentPrice(now) <= f.Max).ToList();
            if (f.Discount) products = products.Where(p => p.HasDiscount(now)).ToList();
        }
        else products.Clear();
        if (f.Sort == "popular")
        {
            var sales = await db.OrderItems.Where(i => db.Orders.Any(o => o.Id == i.OrderId && o.PaymentSucceeded && o.PaymentMethod != PaymentMethod.Cash)).GroupBy(i => i.ProductId).Select(g => new { Id = g.Key, Count = g.Sum(i => i.Quantity) }).ToDictionaryAsync(x => x.Id, x => x.Count);
            products = products.OrderByDescending(p => sales.GetValueOrDefault(p.Id)).ThenBy(p => p.Name).ToList();
        }
        else products = f.Sort switch { "price" => products.OrderBy(p => p.CurrentPrice(now)).ToList(), "price_desc" => products.OrderByDescending(p => p.CurrentPrice(now)).ToList(), _ => products.OrderBy(p => p.Name).ToList() };
        return View(new CatalogPage(products, await db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(), f));
    }
    public async Task<IActionResult> Details(int id)
    {
        var product = await db.Products.AsNoTracking().Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted && !p.IsHidden);
        return product == null ? NotFound() : View(product);
    }
}
