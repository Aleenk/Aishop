using System.Diagnostics;
using AIShop.Data;
using AIShop.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace AIShop.Controllers;
public class HomeController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index() { if(User.IsInRole("Admin"))return RedirectToAction("Index","Admin"); ViewBag.ProductCount = await db.Products.CountAsync(p => !p.IsHidden && !p.IsDeleted); var products=await db.Products.AsNoTracking().Include(p=>p.Category).Where(p=>!p.IsDeleted && !p.IsHidden).OrderByDescending(p=>p.StockQuantity>0).ThenByDescending(p=>p.Id).ToListAsync(); ViewBag.Featured=products.GroupBy(p=>p.CategoryId).Select(g=>g.First()).Take(4).ToList(); return View(await db.Categories.AsNoTracking().ToListAsync()); }
    public IActionResult Privacy() => View();
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
