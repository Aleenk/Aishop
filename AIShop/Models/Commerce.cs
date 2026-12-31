using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace AIShop.Models;
public class Cart
{
    public int Id { get; set; }
    public string? UserId { get; set; }
    [MaxLength(64)] public string? GuestToken { get; set; }
    [ConcurrencyCheck] public int Revision { get; set; }
    public List<CartItem> Items { get; set; } = new();
}
public class CartItem
{
    public int Id { get; set; }
    public int CartId { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    [Range(1, 999)] public int Quantity { get; set; }
}
public enum OrderStatus { Pending, Processing, Shipped, Delivered }
public class Order
{
    public int Id { get; set; }
    [Required] public string UserId { get; set; } = "";
    public Guid CheckoutId { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public OrderStatus Status { get; set; }
    public bool PaymentSucceeded { get; set; }
    public int? CustomerOrderNumber {get;set;}
    [MaxLength(100)] public string? CustomerName {get;set;}
    [MaxLength(40)] public string? CustomerPhone {get;set;}
    [MaxLength(256)] public string? CustomerEmail {get;set;}
    public PaymentMethod PaymentMethod {get;set;}
    public FulfillmentMethod FulfillmentMethod {get;set;}
    [MaxLength(100)] public string? City {get;set;}
    [MaxLength(150)] public string? Street {get;set;}
    [MaxLength(20)] public string? HouseNumber {get;set;}
    [MaxLength(20)] public string? Apartment {get;set;}
    [MaxLength(20)] public string? Floor {get;set;}
    [MaxLength(10)] public string? PostalCode {get;set;}
    [MaxLength(500)] public string? DeliveryNotes {get;set;}
    [MaxLength(300)] public string? PickupAddress {get;set;}
    [MaxLength(500)] public string? PickupInstructions {get;set;}
    public DateTime? PaymentCollectedUtc {get;set;}
    [Column(TypeName = "decimal(18,2)")] public decimal Total { get; set; }
    public List<OrderItem> Items { get; set; } = new();
}
public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    [MaxLength(150)] public string ProductName { get; set; } = "";
    [MaxLength(500)] public string ImageUrl { get; set; } = "";
    [MaxLength(100)] public string? CategoryName {get;set;}
    [MaxLength(4000)] public string? Specifications {get;set;}
    public bool IsIllustration {get;set;}
    [Column(TypeName = "decimal(18,2)")] public decimal OriginalPrice { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
}
public class CheckoutAttempt
{
    public Guid Id { get; set; }
    [Required] public string UserId { get; set; } = "";
    public int CartId { get; set; }
    public int Revision { get; set; }
    public int? BuyNowProductId { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal Total { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(20)] public string State { get; set; } = "Pending";
}

public record CatalogPage(List<Product> Products, List<Category> Categories, CatalogFilter Filter);
public class CatalogFilter
{
    [StringLength(200)] public string? Q { get; set; }
    public int? CategoryId { get; set; }
    [Range(typeof(decimal), "0", "99999999.99")] public decimal? Min { get; set; }
    [Range(typeof(decimal), "0", "99999999.99")] public decimal? Max { get; set; }
    public bool InStock { get; set; }
    public bool Discount { get; set; }
    public string Sort { get; set; } = "name";
}
public class ProductForm : IValidatableObject
{
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [Required, StringLength(2000)] public string Description { get; set; } = "";
    [Required, StringLength(4000)] public string Specifications { get; set; } = "";
    [Range(typeof(decimal), "0.01", "99999999.99")] public decimal Price { get; set; }
    [Range(0, int.MaxValue)] public int StockQuantity { get; set; }
    [Range(1, int.MaxValue)] public int CategoryId { get; set; }
    public IFormFile? Image { get; set; }
    public bool IsHidden { get; set; }
    public decimal? DiscountPrice { get; set; }
    public DateTime? DiscountStartUtc { get; set; }
    public DateTime? DiscountEndUtc { get; set; }
    public IEnumerable<ValidationResult> Validate(ValidationContext c)
    {
        if (Price != decimal.Round(Price, 2)) yield return new("המחיר מוגבל לשתי ספרות אחרי הנקודה.");
        if (DiscountPrice.HasValue || DiscountStartUtc.HasValue || DiscountEndUtc.HasValue)
        {
            if (!DiscountPrice.HasValue || !DiscountStartUtc.HasValue || !DiscountEndUtc.HasValue)
                yield return new("למבצע יש למלא מחיר, התחלה וסיום; לביטול יש לרוקן את שלושתם.");
            else
            {
                if (DiscountPrice <= 0 || DiscountPrice >= Price || DiscountPrice != decimal.Round(DiscountPrice.Value, 2)) yield return new("מחיר המבצע חייב להיות חיובי, קטן מהמחיר הרגיל ובדיוק של אגורות.");
                if (DiscountEndUtc <= DiscountStartUtc || DiscountEndUtc - DiscountStartUtc > TimeSpan.FromDays(7)) yield return new("מבצע חייב להימשך יותר מאפס ועד שבעה ימים.");
            }
        }
    }
}
public class RegisterForm
{
    [Required(ErrorMessage="יש להזין שם מלא."), StringLength(100, MinimumLength = 2,ErrorMessage="שם מלא צריך להכיל בין 2 ל־100 תווים.")] public string FullName { get; set; } = "";
    [Required(ErrorMessage="יש להזין כתובת דואר."), EmailAddress(ErrorMessage="כתובת הדואר אינה תקינה."), StringLength(256)] public string Email { get; set; } = "";
    [Required(ErrorMessage="יש להזין סיסמה."), DataType(DataType.Password), MinLength(8,ErrorMessage="הסיסמה חייבת להכיל לפחות 8 תווים.")] public string Password { get; set; } = "";
    [Compare(nameof(Password),ErrorMessage="הסיסמאות אינן תואמות."), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}
public class LoginForm
{
    [Required(ErrorMessage="יש להזין כתובת דואר."), EmailAddress(ErrorMessage="כתובת הדואר אינה תקינה.")] public string Email { get; set; } = "";
    [Required(ErrorMessage="יש להזין סיסמה."), DataType(DataType.Password)] public string Password { get; set; } = "";
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}
