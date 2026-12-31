using System.Globalization;
using AIShop.Models;
namespace AIShop.Services;
public static class AiComparisonBuilder {
 public static Dictionary<string,string> Parse(string text) {
  var result=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  foreach(var part in text.Split([';','\n'],StringSplitOptions.RemoveEmptyEntries)){int colon=part.IndexOf(':');if(colon>0){var key=part[..colon].Trim();var value=part[(colon+1)..].Trim();if(key.Length>0&&value.Length>0)result[key]=value;}}
  return result;
 }
 public static AiComparison Build(IReadOnlyList<AiProduct> products,string language) {
  var a=products[0];var b=products[1];var first=Parse(a.Specifications);var second=Parse(b.Specifications);
  string Missing=language=="ar"?"غير مذكور":language=="en"?"Not stated":"לא צוין";
  string Label(string he,string en,string ar)=>language=="ar"?ar:language=="en"?en:he;
  var rows=new List<AiComparisonRow>{new(Label("מחיר","Price","السعر"),a.Price.ToString("N2",CultureInfo.InvariantCulture)+" ₪",b.Price.ToString("N2",CultureInfo.InvariantCulture)+" ₪",a.Price!=b.Price,false),new(Label("כמות במלאי","Stock","المخزون"),a.Stock.ToString(),b.Stock.ToString(),a.Stock!=b.Stock,false)};
  var missing=new List<string>();
  void Add(string label,string[] aliases){string? Find(Dictionary<string,string>d)=>aliases.Select(k=>d.GetValueOrDefault(k)).FirstOrDefault(v=>v!=null);var left=Find(first);var right=Find(second);bool unknown=left==null||right==null;rows.Add(new(label,left??Missing,right??Missing,!unknown&&!string.Equals(left,right,StringComparison.OrdinalIgnoreCase),unknown));if(unknown)missing.Add(label);foreach(var alias in aliases){first.Remove(alias);second.Remove(alias);}}
  Add(Label("מסך","Display","الشاشة"),["מסך","display","screen"]);
  Add(Label("זיכרון RAM","RAM","ذاكرة RAM"),["RAM","זיכרון","memory"]);
  Add(Label("אחסון","Storage","التخزين"),["אחסון","storage","SSD"]);
  Add(Label("מעבד","Processor","المعالج"),["מעבד","CPU","processor"]);
  Add(Label("משקל","Weight","الوزن"),["משקל","weight"]);
  Add(Label("חיי סוללה","Battery life","مدة البطارية"),["חיי סוללה","זמן האזנה","battery life"]);
  foreach(var key in first.Keys.Concat(second.Keys).Distinct(StringComparer.OrdinalIgnoreCase).ToList())Add(key,[key]);
  return new(a.Id,b.Id,a.Name,b.Name,Math.Abs(a.Price-b.Price),rows,missing);
 }
 public static string Summary(AiComparison c,string language) {
  var price=c.PriceDifference.ToString("N2",CultureInfo.InvariantCulture)+" ₪";
  var known=c.Rows.Skip(2).Where(r=>!r.IsMissing).ToList();
  if(language=="en")return "Comparison of "+c.LeftName+" and "+c.RightName+".\n"+(c.PriceDifference==0?"Their prices are the same.":"Price difference: "+price+".")+"\n"+string.Join("\n",known.Select(r=>r.Label+": "+(r.IsDifferent?r.Left+" / "+r.Right:r.Left+" (same in both)")))+(c.MissingFields.Count>0?"\nUnavailable for one or both products: "+string.Join(", ",c.MissingFields)+". No assumptions are made about these details.":"");
  if(language=="ar")return "مقارنة بين "+c.LeftName+" و"+c.RightName+".\n"+(c.PriceDifference==0?"السعر متساوٍ.":"فرق السعر: "+price+".")+"\n"+string.Join("\n",known.Select(r=>r.Label+": "+(r.IsDifferent?r.Left+" / "+r.Right:r.Left+" (متساوٍ)")))+(c.MissingFields.Count>0?"\nمعلومات غير متوفرة لأحد المنتجين أو كليهما: "+string.Join("، ",c.MissingFields)+". لا يمكن افتراضها.":"");
  return "השוואה בין "+c.LeftName+" לבין "+c.RightName+".\n"+(c.PriceDifference==0?"המחירים זהים.":"פער המחיר: "+price+".")+"\n"+string.Join("\n",known.Select(r=>r.Label+": "+(r.IsDifferent?r.Left+" לעומת "+r.Right:r.Left+" — זהה בשניהם")))+(c.MissingFields.Count>0?"\nמידע שלא נמסר עבור אחד המוצרים או שניהם: "+string.Join(", ",c.MissingFields)+". אין להסיק לגביו יתרון של מוצר מסוים.":"");
 }
}
