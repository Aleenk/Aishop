using AIShop.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
namespace AIShop.Controllers;
public class CartController(CartService carts) : Controller
{
    public async Task<IActionResult> Index() => User.IsInRole("Admin")?RedirectToAction("Index","Admin"):View(await carts.GetAsync());
    [HttpPost]
    public async Task<IActionResult> Add(int id, int quantity = 1)
    {
        if(User.IsInRole("Admin"))return RedirectToAction("Index","Admin");
        if (!ModelState.IsValid) { TempData["Error"] = "כמות או מזהה מוצר אינם תקינים."; return RedirectToAction(nameof(Index)); }
        try { await carts.ChangeAsync(id, quantity, true); TempData["Success"] = "המוצר נוסף לעגלה."; }
        catch (ShopException e) { TempData["Error"] = e.Message; }
        return RedirectToAction(nameof(Index));
    }
    [HttpPost]
    public async Task<IActionResult> Update(int id, int quantity)
    {
        if(User.IsInRole("Admin"))return RedirectToAction("Index","Admin");
        if (!ModelState.IsValid) { TempData["Error"] = "יש להזין כמות שלמה ותקינה."; return RedirectToAction(nameof(Index)); }
        try { await carts.ChangeAsync(id, quantity); } catch (ShopException e) { TempData["Error"] = e.Message; }
        return RedirectToAction(nameof(Index));
    }
    [HttpPost]
    public async Task<IActionResult> BuyNow(int id, int quantity = 1)
    {
        if(User.IsInRole("Admin"))return RedirectToAction("Index","Admin");
        if (!ModelState.IsValid) { TempData["Error"] = "יש להזין כמות שלמה ותקינה."; return RedirectToAction(nameof(Index)); }
        try { await carts.ChangeAsync(id, quantity); return RedirectToAction("Index", "Checkout", new { productId = id }); }
        catch (ShopException e) { TempData["Error"] = e.Message; return RedirectToAction("Details", "Products", new { id }); }
    }
}
