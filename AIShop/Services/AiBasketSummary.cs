using System.Globalization;
using System.Text.RegularExpressions;
using AIShop.Data;
using AIShop.Models;
using Microsoft.EntityFrameworkCore;
namespace AIShop.Services;
// A summary is a read of verified selections, not a new product recommendation.
public static class AiBasketSummary {
 public static bool IsRequested(string question){
  if(Regex.IsMatch(question,@"תציע|הצע|תחליף|במקום|שכח|אפס|התחל מחדש|recommend|suggest|instead|forget|reset|اقترح|بدل|انس|ابدأ",RegexOptions.IgnoreCase))return false;
  return Regex.IsMatch(question,@"בחרנו|שבחרתי|שבחרת|בחירות|chosen|selected|our selection|اخترنا|اخترت|اختارنا|اختيارات",RegexOptions.IgnoreCase)
    && Regex.IsMatch(question,@"יחד|ביחד|סה.?כ|סך|עולים|מחיר|כמה|סכם|total|together|cost|price|summary|المجموع|مع بعض|سعر|كم|ملخص",RegexOptions.IgnoreCase);
 }
 public static void Recover(AiConversationState state,List<AiConversationTurn> history){
  if(state.BasketProductIds.Length>0||!state.SelectedProductId.HasValue)return;
  var plan=history.LastOrDefault(t=>Regex.IsMatch(t.Answer,@"^הבחירה:|^Selected:|^الاختيار:")&&Regex.IsMatch(t.Answer,@"סה״כ עם|Total including|المجموع مع"));
  if(plan!=null && plan.ProductIds.Length>0)state.BasketProductIds=new[]{state.SelectedProductId.Value}.Concat(plan.ProductIds).Distinct().Take(12).ToArray();
 }
 public static async Task<AiReply> BuildAsync(ApplicationDbContext db,AiConversationState state,string language,CancellationToken ct){
  string Local(string he,string en,string ar)=>language=="ar"?ar:language=="en"?en:he;
  var ids=state.BasketProductIds.Distinct().Take(12).ToArray();
  if(ids.Length==0)return new(Local("איזה מוצרים לצרף לסיכום? עדיין לא נשמר כאן שילוב של מוצרים שנבחרו יחד.","Which items should I summarize? No combined selection has been saved in this conversation yet.","أي منتجات ألخص لك؟ لسه ما في مجموعة منتجات محفوظة اخترناها مع بعض."),[]);
  var products=await db.Products.AsNoTracking().Include(p=>p.Category).Where(p=>ids.Contains(p.Id)&&!p.IsDeleted&&!p.IsHidden).ToListAsync(ct);
  var ordered=ids.Select(id=>products.FirstOrDefault(p=>p.Id==id)).Where(p=>p!=null).Cast<Product>().ToArray();var now=DateTime.UtcNow;
  var cards=ordered.Select(p=>new AiProduct(p.Id,p.Name,p.Category!.Name,p.CurrentPrice(now),p.Price,p.StockQuantity,p.Specifications,CatalogArt.Image(p))).ToArray();
  if(ordered.Length!=ids.Length)return new(Local("חלק מהמוצרים שבחרנו אינם זמינים עוד בקטלוג. לא ניתן לאשר סכום מלא לשילוב הקודם; יש לבחור להם חלופה.","Some selected items are no longer available in the catalog. I cannot confirm a complete total for the previous selection; replacements are needed.","بعض المنتجات اللي اخترناها ما عادت متاحة بالكتالوج. ما بقدر أأكد المجموع الكامل قبل ما نختار بديل."),cards);
  string Money(decimal n)=>n.ToString("N2",CultureInfo.InvariantCulture)+" ₪";
  var lines=ordered.Select(p=>p.Name+" — "+Money(p.CurrentPrice(now))+(p.StockQuantity>0?"":Local(" (אזל מהמלאי)"," (out of stock)"," (غير متوفر بالمخزون)")));
  decimal total=ordered.Sum(p=>p.CurrentPrice(now));
  var message=Local("סיכום המוצרים שבחרנו בשיחה:","Summary of the items selected in this conversation:","ملخص المنتجات اللي اخترناها بالمحادثة:")+"\n"+string.Join("\n",lines)+"\n"+Local("סה״כ יחד: ","Total together: ","المجموع مع بعض: ")+Money(total)+".";
  if(state.TotalBudget.HasValue)message+="\n"+(total<=state.TotalBudget?Local("יתרה בתקציב: ","Budget remaining: ","المتبقي بالميزانية: "):Local("חריגה מהתקציב: ","Over budget by: ","الزيادة عن الميزانية: "))+Money(Math.Abs(state.TotalBudget.Value-total))+".";
  message+="\n"+Local("לפי המחירים הנוכחיים בחנות. זהו סיכום שיחה; לא נוספו מוצרים לעגלה.","Based on current shop prices. This is a conversation summary; no items were added to the cart.","حسب أسعار المتجر الحالية. هذا ملخص للمحادثة، ما أضفنا منتجات للسلة.");
  return new(message,cards);
 }
}
