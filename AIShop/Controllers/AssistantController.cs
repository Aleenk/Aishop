using AIShop.Services;
using AIShop.Data;
using AIShop.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
namespace AIShop.Controllers;
public class AssistantController(AiShoppingService ai, AiSettingsStore settings, ApplicationDbContext db, IHttpContextAccessor accessor) : Controller
{
    public IActionResult Index(){ViewBag.Configured=settings.IsConfigured;return View();}
    [HttpPost] public IActionResult Clear(){AiConversationStore.Clear(HttpContext.Session);return Json(new{ok=true});}
    [HttpGet] public async Task<IActionResult> History(CancellationToken cancellation){
        Response.Headers.CacheControl="no-store";
        var history=AiConversationStore.Read(AiConversationStore.Session(accessor));
        var ids=history.SelectMany(t=>t.ProductIds).Distinct().ToArray();
        var products=await db.Products.AsNoTracking().Include(p=>p.Category).Where(p=>ids.Contains(p.Id)&&!p.IsDeleted&&!p.IsHidden).ToListAsync(cancellation);
        var turns=history.Select(t=>{
            var current=t.ProductIds.Select(id=>products.FirstOrDefault(p=>p.Id==id)).Where(p=>p!=null).Select(p=>new AiProduct(p!.Id,p.Name,p.Category!.Name,p.CurrentPrice(DateTime.UtcNow),p.Price,p.StockQuantity,p.Specifications,CatalogArt.Image(p))).ToArray();
            AiComparison? comparison=t.Reply?.Comparison!=null && current.Length==2?AiComparisonBuilder.Build(current,System.Text.RegularExpressions.Regex.IsMatch(t.Question,@"[\u0600-\u06ff]")?"ar":System.Text.RegularExpressions.Regex.IsMatch(t.Question,@"[\u0590-\u05ff]")?"he":"en"):null;
            return new {question=t.Question,reply=new AiReply(t.Answer,current,comparison)};
        });
        return Json(new {turns});
    }
    [HttpPost]
    public async Task<IActionResult> Ask([FromBody] AiQuestion? input, CancellationToken cancellation)
    {
        if (input == null || string.IsNullOrWhiteSpace(input.Question) || input.Question.Length > 1000) return BadRequest(new { message = "יש לכתוב שאלה באורך של עד 1,000 תווים." });
        if (input.SimulateFailure && !User.IsInRole("Admin")) return StatusCode(403, new { message = "הדגמת תקלה זמינה למנהל בלבד." });
        try { return Json(await ai.AskAsync(input.Question, input.SimulateFailure, cancellation)); }
        catch (AiUnavailableException e) { return StatusCode(503, new { message = e.Message, code=e.Code }); }
    }
}
