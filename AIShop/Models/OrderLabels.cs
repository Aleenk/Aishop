namespace AIShop.Models;
public static class OrderLabels {
 public static string Status(Order o)=>Status(o.Status,o.FulfillmentMethod);
 public static string Status(OrderStatus status,FulfillmentMethod method=FulfillmentMethod.HomeDelivery)=>status switch {OrderStatus.Pending=>"ממתינה לטיפול",OrderStatus.Processing=>"בטיפול",OrderStatus.Shipped=>method==FulfillmentMethod.Pickup?"מוכנה לאיסוף":"נשלחה",OrderStatus.Delivered=>method==FulfillmentMethod.Pickup?"נאספה":"נמסרה",_=>"מצב לא ידוע"};
 public static string Payment(Order o)=>o.PaymentMethod==PaymentMethod.Cash?(o.PaymentSucceeded?"מזומן — סומנה גבייה":"מזומן — ממתין לגבייה"):o.PaymentSucceeded?"התשלום המדומה אושר":"התשלום לא אושר";
 public static string Method(Order o)=>o.PaymentMethod switch {PaymentMethod.CardSimulation=>"אשראי (הדמיה)",PaymentMethod.Cash=>"מזומן",_=>"תשלום מדומה — אמצעי לא תועד"};
 public static string Delivery(Order o)=>o.FulfillmentMethod switch{FulfillmentMethod.HomeDelivery=>"משלוח לבית",FulfillmentMethod.Pickup=>"איסוף עצמי",_=>"לא תועד בהזמנה הקודמת"};
 public static string ItemImage(OrderItem i)=>CatalogArt.Image(new Product{Name=i.ProductName,ImageUrl=i.ImageUrl,Category=new Category{Name=i.CategoryName??i.ProductName}});
 public static bool ItemIllustration(OrderItem i)=>i.IsIllustration||i.ImageUrl.EndsWith("product-placeholder.svg",StringComparison.OrdinalIgnoreCase);
}
