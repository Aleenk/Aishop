namespace AIShop.Models;
public static class CatalogArt {
 public static bool IsIllustration(Product p)=>string.IsNullOrWhiteSpace(p.ImageUrl)||p.ImageUrl.EndsWith("product-placeholder.svg",StringComparison.OrdinalIgnoreCase);
 public static string CategoryImage(string? name) {
  var stem=name?.Contains("מחשב")==true?"laptops":name?.Contains("טלפונ")==true?"phones":name?.Contains("אוזנ")==true?"headphones":name?.Contains("אביזר")==true?"accessories":null;
  return stem==null?"/images/product-placeholder.svg":"/images/store-v3/"+stem+".png";
 }
 public static string Image(Product p) {
  if(!IsIllustration(p))return p.ImageUrl;
  string? stem=p.Name.Contains("עכבר")?"mouse":p.Name.Contains("מקלדת")?"keyboard":p.Name.Contains("תחנת חיבור")?"hub":p.Name.Contains("מטען")?"charger":p.Name.Contains("SSD")&&!p.Name.Contains("מחשב")?"ssd":p.Name.Contains("תיק")?"bag":p.Name.Contains("ספורט")&&p.Name.Contains("אוזנ")?"sports-earbuds":p.Name.Contains("כפתור")?"earbuds":p.Name.Contains(" חוטיות")?"wired-earphones":p.Name.Contains("אוזנ")&&p.Name.Contains("גיימינג")?"gaming-headset":null;
  return stem==null?CategoryImage(p.Category?.Name):"/images/store-v3/"+stem+".png";
 }
}