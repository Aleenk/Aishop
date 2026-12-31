using System.Globalization;
using System.Text.RegularExpressions;
using AIShop.Models;
namespace AIShop.Services;
// The provider identifies intent; product facts and missing-data outcomes come from the catalog.
public static class AiCatalogFacts {
 sealed record Field(string Id,string He,string En,string Ar,string Pattern,string[] Keys);
 static readonly Field[] Fields=[
  new("price","מחיר","Price","السعر",@"מחיר|price|cost|سعر|ثمن",[]),
  new("stock","כמות במלאי","Stock","المخزون",@"מלאי|יחידות|stock|inventory|مخزون|كمية",[]),
  new("processor","דגם המעבד","Processor model","موديل المعالج",@"מעבד|processor|\bcpu\b|معالج",["מעבד","CPU","processor","processor model","דגם מעבד","דגם המעבד","المعالج","معالج"]),
  new("ram","זיכרון RAM","RAM","ذاكرة RAM",@"\bram\b|ראם|זיכרון|ذاكرة",["RAM","זיכרון","memory","ذاكرة"]),
  new("storage","אחסון","Storage","التخزين",@"אחסון|storage|\bssd\b|تخزين",["אחסון","storage","SSD","التخزين"]),
  new("screen","מסך","Display","الشاشة",@"מסך|display|screen|شاشة",["מסך","display","screen","الشاشة"]),
  new("weight","משקל","Weight","الوزن",@"משקל|weight|وزن",["משקל","weight","الوزن"]),
  new("battery","חיי סוללה","Battery life","مدة البطارية",@"סוללה|battery|بطارية",["חיי סוללה","זמן האזנה","battery life","مدة البطارية"])
 ];
 public static bool HasBudget(string question)=>Regex.IsMatch(question,@"(?:עד|under|below|max(?:imum)?|מקסימום|תקציב|budget|ميزاني(?:ة|تي)|لغاية)\s*[₪$]?\s*[0-9]",RegexOptions.IgnoreCase);
 static string Normalize(string text)=>Regex.Replace(text.ToLowerInvariant(),@"[^\p{L}\p{N}]","");
 static Product[] Named(string question,IReadOnlyList<Product> catalog){var q=Normalize(question);var matches=catalog.Where(p=>Normalize(p.Name).Length>=4&&q.Contains(Normalize(p.Name))).ToArray();return matches.Where(p=>!matches.Any(other=>other.Id!=p.Id&&Normalize(other.Name).Length>Normalize(p.Name).Length&&Normalize(other.Name).Contains(Normalize(p.Name)))).Take(3).ToArray();}
 public static AiReply? TryAnswer(AiSelection selection,string question,IReadOnlyList<Product> catalog,IReadOnlyList<AiConversationTurn> history,string language){
  if(selection.Intent is "compare" or "summary" || selection.CheckColors || selection.BudgetPlan)return null;
  var named=Named(question,catalog);
  bool reference=Regex.IsMatch(question,@"הזה|הזאת|אותו|שלה?ו|\bthis\b|\bthat\b|\bits\b|هذا|هاد|هاي",RegexOptions.IgnoreCase);
  if(HasBudget(question)&&named.Length==0&&!reference)return null; // A budget query searches; it is not a price lookup.
  bool questionShape=Regex.IsMatch(question,@"(?:^|\s)(?:מה|כמה|איזה|האם|what|which|how|is|does|شو|ايش|ما|كم|هل)\b|[?؟]",RegexOptions.IgnoreCase);
  bool searchVerb=Regex.IsMatch(question,@"מחפש|רוצה|תציע|recommend|looking for|\bwant\b|بدي|ابحث",RegexOptions.IgnoreCase);
  var fields=Fields.Where(f=>Regex.IsMatch(question,f.Pattern,RegexOptions.IgnoreCase) || (selection.Intent=="answer"&&(selection.RequestedFields??[]).Contains(f.Id,StringComparer.OrdinalIgnoreCase))).ToArray();
  if(fields.Length==0 || (!questionShape && selection.Intent!="answer" && !(named.Length>0&&!searchVerb)))return null;
  Product[] targets=named;
  if(targets.Length==0 && reference){var previous=history.LastOrDefault(t=>t.ProductIds.Length>0)?.ProductIds??[];if(previous.Length==1)targets=catalog.Where(p=>p.Id==previous[0]).ToArray();else if(previous.Length>1)return Clarify(language);}
  if(targets.Length==0&&!reference)targets=(selection.ProductIds??[]).Distinct().Select(id=>catalog.FirstOrDefault(p=>p.Id==id)).Where(p=>p!=null).Cast<Product>().Take(3).ToArray();
  if(targets.Length==0)return Clarify(language);
  string Local(string he,string en,string ar)=>language=="ar"?ar:language=="en"?en:he;
  var paragraphs=new List<string>();
  foreach(var product in targets){var stored=AiComparisonBuilder.Parse(product.Specifications);var lines=new List<string>{product.Name};foreach(var field in fields){
   var value=field.Id switch {"price"=>product.CurrentPrice(DateTime.UtcNow).ToString("N2",CultureInfo.InvariantCulture)+" ₪","stock"=>product.StockQuantity.ToString(CultureInfo.InvariantCulture),_=>field.Keys.Select(k=>stored.GetValueOrDefault(k)).FirstOrDefault(v=>!string.IsNullOrWhiteSpace(v))};
   if(value!=null&&Regex.IsMatch(value,@"^(?:לא צוין|לא ידוע|not stated|not specified|unknown|n/?a|غير متوفر|غير مذكور)$",RegexOptions.IgnoreCase))value=null;
   lines.Add(Local(field.He,field.En,field.Ar)+": "+(value??Local("המידע אינו מופיע במפרט השמור בחנות.","This information is not available in the shop's stored specifications.","المعلومة مش موجودة بالمواصفات المسجلة بالمتجر.")));
  }paragraphs.Add(string.Join("\n",lines));}
  return new(string.Join("\n\n",paragraphs),targets.Select(p=>new AiProduct(p.Id,p.Name,p.Category!.Name,p.CurrentPrice(DateTime.UtcNow),p.Price,p.StockQuantity,p.Specifications,CatalogArt.Image(p))).ToArray());
 }
 static AiReply Clarify(string language)=>new(language=="ar"?"أي منتج تقصد؟ اكتب اسمه كما يظهر في الكتالوج؛ ما بقدر أحدد معلومات منتج بدون تحديده.":language=="en"?"Which product do you mean? Please name it as shown in the catalog so I can check its recorded details.":"לאיזה מוצר הכוונה? כתבי את שמו כפי שמופיע בקטלוג כדי שאבדוק את הפרטים שלו.",[]);
 public static AiReply NoMatches(string language)=>new(language=="ar"?"ما لقيت منتجات متوفرة بالمخزون تطابق الميزانية والمواصفات المطلوبة. ممكن تغيير الميزانية أو أحد الشروط.":language=="en"?"No in-stock products match the requested budget and features. You can change the budget or one of the requirements.":"לא נמצאו בחנות מוצרים במלאי שמתאימים לתקציב ולמאפיינים שביקשת. אפשר לשנות את התקציב או אחד התנאים.",[]);
}
