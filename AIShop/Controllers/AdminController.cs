using AIShop.Data;
using AIShop.Models;
using AIShop.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace AIShop.Controllers;
[Authorize(Roles = "Admin")]
public class AdminController(ApplicationDbContext db, ProductImages images, AiSettingsStore aiSettings, AiShoppingService assistant,FulfillmentService fulfillment) : Controller
{
    public async Task<IActionResult> Index(string? q=null,int page=1) {
        var all=db.Products.AsNoTracking().Where(p=>!p.IsDeleted);
        ViewBag.ProductTotal=await all.CountAsync();ViewBag.HiddenCount=await all.CountAsync(p=>p.IsHidden);ViewBag.OutOfStock=await all.CountAsync(p=>p.StockQuantity==0);
        ViewBag.OrderCount=await db.Orders.CountAsync();ViewBag.PendingCount=await db.Orders.CountAsync(o=>o.Status==OrderStatus.Pending);ViewBag.CustomerCount=await db.Users.CountAsync();ViewBag.AiConfigured=aiSettings.IsConfigured;
        var query=all.Include(p=>p.Category).AsQueryable();if(!string.IsNullOrWhiteSpace(q)){q=q.Trim();query=query.Where(p=>p.Name.Contains(q)||p.Category!.Name.Contains(q));}
        var total=await query.CountAsync();int pages=Math.Max(1,(total+9)/10);page=Math.Clamp(page,1,pages);ViewBag.Page=page;ViewBag.Pages=pages;ViewBag.Query=q;ViewBag.FilteredTotal=total;
        return View(await query.OrderBy(p=>p.Name).Skip((page-1)*10).Take(10).ToListAsync());
    }
    async Task CategoriesAsync() => ViewBag.Categories = new SelectList(await db.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name");
    [HttpGet] public async Task<IActionResult> Create() { await CategoriesAsync(); return View("Form", new ProductForm()); }
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var p = await db.Products.FindAsync(id); if (p == null || p.IsDeleted) return NotFound();
        ViewBag.Id = id; await CategoriesAsync(); return View("Form", new ProductForm { Name = p.Name, Description = p.Description, Specifications = p.Specifications, Price = p.Price, StockQuantity = p.StockQuantity, CategoryId = p.CategoryId, IsHidden = p.IsHidden, DiscountPrice = p.DiscountPrice, DiscountStartUtc = p.DiscountStartUtc, DiscountEndUtc = p.DiscountEndUtc });
    }
    [HttpPost] public Task<IActionResult> Create(ProductForm model) => SaveAsync(null, model);
    [HttpPost] public Task<IActionResult> Edit(int id, ProductForm model) => SaveAsync(id, model);
    async Task<IActionResult> SaveAsync(int? id, ProductForm m)
    {
        var p = id.HasValue ? await db.Products.FindAsync(id) : new Product(); if (p == null || p.IsDeleted) return NotFound();
        if (!await db.Categories.AnyAsync(c => c.Id == m.CategoryId)) ModelState.AddModelError(nameof(m.CategoryId), "הקטגוריה אינה קיימת.");
        if (!id.HasValue && m.Image == null) ModelState.AddModelError(nameof(m.Image), "יש לבחור תמונת מוצר.");
        string? url = null;
        if (ModelState.IsValid && m.Image != null) { var r = await images.SaveAsync(m.Image); url = r.Url; if (r.Error != null) ModelState.AddModelError(nameof(m.Image), r.Error); }
        if (!ModelState.IsValid) { ViewBag.Id = id; await CategoriesAsync(); return View("Form", m); }
        p.Name = m.Name.Trim(); p.Description = m.Description.Trim(); p.Specifications = m.Specifications.Trim(); p.Price = m.Price; p.StockQuantity = m.StockQuantity; p.CategoryId = m.CategoryId; p.IsHidden = m.IsHidden;
        p.DiscountPrice = m.DiscountPrice; p.DiscountStartUtc = m.DiscountStartUtc; p.DiscountEndUtc = m.DiscountEndUtc;
        if (url != null) p.ImageUrl = url; if (!id.HasValue) db.Products.Add(p); try { await db.SaveChangesAsync(); } catch (DbUpdateConcurrencyException) { ModelState.AddModelError("", "המלאי עודכן ברכישה מקבילה. פתחי שוב את העריכה לפני שינוי המלאי."); ViewBag.Id = id; await CategoriesAsync(); return View("Form", m); }
        TempData["Success"] = "המוצר נשמר בהצלחה."; return RedirectToAction(nameof(Index));
    }
    [HttpPost]
    public async Task<IActionResult> UpdateImage(int id, IFormFile? image)
    {
        var p = await db.Products.FindAsync(id); if (p == null || p.IsDeleted) return NotFound(); var r = await images.SaveAsync(image);
        if (r.Error != null) TempData["Error"] = r.Error; else { p.ImageUrl = r.Url!; await db.SaveChangesAsync(); TempData["Success"] = "התמונה עודכנה."; }
        return RedirectToAction(nameof(Index));
    }
    [HttpPost] public async Task<IActionResult> ToggleHidden(int id) { var p = await db.Products.FindAsync(id); if (p == null || p.IsDeleted) return NotFound(); p.IsHidden = !p.IsHidden; await db.SaveChangesAsync(); return RedirectToAction(nameof(Index)); }
    [HttpPost] public async Task<IActionResult> Delete(int id) { var p = await db.Products.FindAsync(id); if (p == null) return NotFound(); p.IsDeleted = true; p.IsHidden = true; await db.SaveChangesAsync(); TempData["Success"] = "המוצר הוסר מהקטלוג; היסטוריית ההזמנות נשמרה."; return RedirectToAction(nameof(Index)); }
    public async Task<IActionResult> Categories() => View(await db.Categories.OrderBy(c => c.Name).ToListAsync());
    [HttpPost]
    public async Task<IActionResult> SaveCategory(int? id, string? name)
    {
        if (!ModelState.IsValid || (id.HasValue && id.Value <= 0))
        {
            TempData["Error"] = "מזהה הקטגוריה אינו תקין. רענני את העמוד ונסי שוב.";
            return RedirectToAction(nameof(Categories));
        }
        name = name?.Trim(); if (string.IsNullOrWhiteSpace(name) || name.Length > 100) { TempData["Error"] = "יש להזין שם קטגוריה באורך עד 100 תווים."; return RedirectToAction(nameof(Categories)); }
        if (await db.Categories.AnyAsync(c => c.Name == name && c.Id != id)) { TempData["Error"] = "שם הקטגוריה כבר קיים."; return RedirectToAction(nameof(Categories)); }
        var c = id.HasValue ? await db.Categories.FindAsync(id) : new Category(); if (c == null) return NotFound(); c.Name = name; if (!id.HasValue) db.Categories.Add(c); await db.SaveChangesAsync(); return RedirectToAction(nameof(Categories));
    }
    [HttpPost]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        if (await db.Categories.CountAsync() <= 4 || await db.Products.AnyAsync(p => p.CategoryId == id)) TempData["Error"] = "יש לשמור לפחות ארבע קטגוריות, ואין להסיר קטגוריה הקשורה למוצרים (גם מוסרים).";
        else { var c = await db.Categories.FindAsync(id); if (c == null) return NotFound(); db.Categories.Remove(c); try { await db.SaveChangesAsync(); } catch (DbUpdateException) { TempData["Error"] = "הקטגוריה בשימוש ולא הוסרה."; } }
        return RedirectToAction(nameof(Categories));
    }
    public async Task<IActionResult> Orders(string? userId) {
        ViewBag.Customer=userId;
        var names=await db.UserClaims.Where(c=>c.ClaimType==System.Security.Claims.ClaimTypes.GivenName).AsNoTracking().ToListAsync();
        var users=await db.Users.AsNoTracking().ToListAsync();
        ViewBag.Names=users.ToDictionary(u=>u.Id,u=>names.FirstOrDefault(c=>c.UserId==u.Id)?.ClaimValue??u.Email??"לקוח/ה");
        return View(await db.Orders.AsNoTracking().Include(o=>o.Items).Where(o=>userId==null||o.UserId==userId).OrderByDescending(o=>o.CreatedUtc).ToListAsync());
    }
    [HttpPost] public async Task<IActionResult> Status(int id,OrderStatus status) {
        if(!ModelState.IsValid||!Enum.IsDefined(status)){TempData["Error"]="סטטוס אינו תקין.";return RedirectToAction(nameof(Orders));}
        var order=await db.Orders.FindAsync(id);if(order==null)return NotFound();
        if(status==OrderStatus.Delivered && order.PaymentMethod==AIShop.Models.PaymentMethod.Cash && !order.PaymentSucceeded){TempData["Error"]="לפני סימון ההזמנה כנמסרה יש לאשר גביית מזומן.";return RedirectToAction(nameof(Orders));}
        order.Status=status;await db.SaveChangesAsync();TempData["Success"]="סטטוס ההזמנה עודכן.";return RedirectToAction(nameof(Orders));
    }
    [HttpPost] public async Task<IActionResult> CollectCash(int id) {
        var order=await db.Orders.FindAsync(id);if(order==null)return NotFound();
        if(order.PaymentMethod!=AIShop.Models.PaymentMethod.Cash){TempData["Error"]="אפשר לסמן גבייה רק להזמנה שנבחר בה מזומן.";return RedirectToAction(nameof(Orders));}
        if(!order.PaymentSucceeded){order.PaymentSucceeded=true;order.PaymentCollectedUtc=DateTime.UtcNow;await db.SaveChangesAsync();}
        TempData["Success"]="גביית המזומן סומנה. המלאי לא הופחת שוב.";return RedirectToAction(nameof(Orders));
    }
    [HttpGet] public async Task<IActionResult> Fulfillment()=>View(await fulfillment.GetAsync());
    [HttpPost] public async Task<IActionResult> Fulfillment(StoreFulfillmentSettings form) {
        if(!ModelState.IsValid)return View(form);
        await fulfillment.SaveAsync(form);TempData["Success"]="פרטי האיסוף נשמרו. ההזמנות שכבר אושרו שומרות את הפרטים שהיו בעת ההזמנה.";return RedirectToAction(nameof(Fulfillment));
    }
    public async Task<IActionResult> Customers()
    {
        var users = await db.Users.AsNoTracking().ToListAsync(); var claims = await db.UserClaims.Where(c => c.ClaimType == System.Security.Claims.ClaimTypes.GivenName).ToListAsync();
        ViewBag.Names = claims.GroupBy(c => c.UserId).ToDictionary(g => g.Key, g => g.First().ClaimValue ?? ""); return View(users);
    }

 [HttpGet] public IActionResult AssistantSettings() {
  ViewBag.HasKey=aiSettings.HasKey;ViewBag.Configured=aiSettings.IsConfigured;
  return View(aiSettings.PublicForm());
 }
 [HttpPost] public async Task<IActionResult> AssistantSettings(AiSettingsForm form) {
  if(!ModelState.IsValid){form.ApiKey=null;ModelState.Remove(nameof(form.ApiKey));ViewBag.HasKey=aiSettings.HasKey;ViewBag.Configured=aiSettings.IsConfigured;return View(form);}
  try{await aiSettings.SaveAsync(form);TempData["Success"]="הגדרות החיבור נשמרו. כעת לחצי על בדיקת חיבור כדי לוודא שהספק משיב.";}
  catch(ShopException e){TempData["Error"]=e.Message;}
  return RedirectToAction(nameof(AssistantSettings));
 }
 [HttpPost] public async Task<IActionResult> TestAssistant(CancellationToken cancellation) {
  try{await assistant.AskAsync("שלום",false,cancellation,connectionTest:true);TempData["Success"]="הבדיקה הצליחה: התקבלה תשובה תקינה מהמודל באמצעות השרת. אפשר לפתוח את הצ׳אט.";}
  catch(AiUnavailableException e){TempData["Error"]="בדיקת החיבור לא הצליחה. "+e.Message;}
  return RedirectToAction(nameof(AssistantSettings));
 }
}
