using System.Security.Claims;
using AIShop.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
namespace AIShop.Controllers;
[Authorize]
public class OrdersController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return View(await db.Orders.AsNoTracking().Include(o=>o.Items).Where(o => o.UserId == uid).OrderByDescending(o => o.CreatedUtc).ToListAsync());
    }
    public async Task<IActionResult> Details(int id)
    {
        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var order = await db.Orders.AsNoTracking().Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id && o.UserId == uid);
        if(order==null)return NotFound();
        ViewBag.JustConfirmed=TempData["OrderConfirmed"] is int orderId && orderId==order.Id;
        return View(order);
    }
}
