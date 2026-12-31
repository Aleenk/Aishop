using System.ComponentModel.DataAnnotations;
namespace AIShop.Models;
public enum PaymentMethod { Unspecified=0, CardSimulation=1, Cash=2 }
public enum FulfillmentMethod { Unspecified=0, HomeDelivery=1, Pickup=2 }
public class CheckoutForm : IValidatableObject {
 public Guid CheckoutId {get;set;}
 [Required,RegularExpression("success|failure",ErrorMessage="יש לבחור תוצאת הדמיה תקינה.")] public string Outcome {get;set;}="success";
 [Required(ErrorMessage="יש להזין שם מלא של מקבל ההזמנה."),StringLength(100,MinimumLength=2,ErrorMessage="השם צריך להכיל בין 2 ל־100 תווים.")] public string CustomerName {get;set;}="";
 [Required(ErrorMessage="יש להזין מספר טלפון."),StringLength(40)] public string CustomerPhone {get;set;}="";
 [EnumDataType(typeof(PaymentMethod),ErrorMessage="אמצעי התשלום אינו תקין.")] public PaymentMethod PaymentMethod {get;set;}=PaymentMethod.CardSimulation;
 [EnumDataType(typeof(FulfillmentMethod),ErrorMessage="אופן המסירה אינו תקין.")] public FulfillmentMethod FulfillmentMethod {get;set;}=FulfillmentMethod.HomeDelivery;
 [StringLength(100)] public string? City {get;set;}
 [StringLength(150)] public string? Street {get;set;}
 [StringLength(20)] public string? HouseNumber {get;set;}
 [StringLength(20)] public string? Apartment {get;set;}
 [StringLength(20)] public string? Floor {get;set;}
 [StringLength(10)] public string? PostalCode {get;set;}
 [StringLength(500)] public string? DeliveryNotes {get;set;}
 public bool AcceptPickupCoordination {get;set;}
 public IEnumerable<ValidationResult> Validate(ValidationContext context) {
  if(CheckoutId==Guid.Empty)yield return new("מזהה האישור חסר. חזרי לעגלה והתחילי מחדש.");
  if(PaymentMethod is not (PaymentMethod.CardSimulation or PaymentMethod.Cash))yield return new("יש לבחור אשראי מדומה או מזומן.");
  if(FulfillmentMethod is not (FulfillmentMethod.HomeDelivery or FulfillmentMethod.Pickup))yield return new("יש לבחור משלוח לבית או איסוף עצמי.");
  var digits=new string((CustomerPhone??"").Where(char.IsAsciiDigit).ToArray());
  if(digits.Length<9 || digits.Length>15 || (CustomerPhone??"").Any(c=>!char.IsAsciiDigit(c) && c is not ('+' or '-' or ' ' or '(' or ')')))yield return new("יש להזין מספר טלפון תקין, בין 9 ל־15 ספרות.",[nameof(CustomerPhone)]);
  if(FulfillmentMethod==FulfillmentMethod.HomeDelivery) {
   if(string.IsNullOrWhiteSpace(City))yield return new("יש להזין עיר או יישוב.",[nameof(City)]);
   if(string.IsNullOrWhiteSpace(Street))yield return new("יש להזין רחוב או תיאור כתובת.",[nameof(Street)]);
   if(string.IsNullOrWhiteSpace(HouseNumber))yield return new("יש להזין מספר בית, או לכתוב 'ללא מספר'.",[nameof(HouseNumber)]);
   if(!string.IsNullOrWhiteSpace(PostalCode) && !System.Text.RegularExpressions.Regex.IsMatch(PostalCode,@"^(?:[0-9]{5}|[0-9]{7})$"))yield return new("המיקוד צריך להכיל 5 או 7 ספרות.",[nameof(PostalCode)]);
  }
  if(PaymentMethod==PaymentMethod.Cash && Outcome!="success")yield return new("במזומן אין הדמיית חיוב אשראי. יש לבחור אישור הזמנה רגיל.");
 }
 public void CopyTo(CheckoutForm target) {
  target.CheckoutId=CheckoutId;target.Outcome=Outcome;target.CustomerName=CustomerName;target.CustomerPhone=CustomerPhone;target.PaymentMethod=PaymentMethod;target.FulfillmentMethod=FulfillmentMethod;target.City=City;target.Street=Street;target.HouseNumber=HouseNumber;target.Apartment=Apartment;target.Floor=Floor;target.PostalCode=PostalCode;target.DeliveryNotes=DeliveryNotes;target.AcceptPickupCoordination=AcceptPickupCoordination;
 }
}
public class CheckoutPage(CheckoutAttempt attempt,Cart cart) : CheckoutForm {
 public CheckoutAttempt Attempt {get;}=attempt;
 public Cart Cart {get;}=cart;
 public StoreFulfillmentSettings Store {get;set;}=new();
}
public class StoreFulfillmentSettings {
 public int Id {get;set;}=1;
 [StringLength(300)] public string? PickupAddress {get;set;}="";
 [StringLength(500)] public string? PickupInstructions {get;set;}="";
 [StringLength(40)] public string? ContactPhone {get;set;}="";
}
