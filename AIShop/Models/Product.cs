using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AIShop.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "יש להזין שם מוצר")]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "יש להזין תיאור מוצר")]
        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "יש להזין נתיב לתמונת המוצר")]
        [StringLength(500)]
        public string ImageUrl { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        [Range(typeof(decimal), "0.01", "99999999.99",
            ErrorMessage = "המחיר חייב להיות בין 0.01 ל־99,999,999.99")]
        public decimal Price { get; set; }

        [Range(0, int.MaxValue,
            ErrorMessage = "המלאי אינו יכול להיות שלילי")]
        public int StockQuantity { get; set; }

        [Required(ErrorMessage = "יש להזין מפרט מוצר")]
        [StringLength(4000)]
        public string Specifications { get; set; } = string.Empty;

        [Range(1, int.MaxValue,
            ErrorMessage = "יש לבחור קטגוריה")]
        public int CategoryId { get; set; }

        public Category? Category { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? DiscountPrice { get; set; }
        public DateTime? DiscountStartUtc { get; set; }
        public DateTime? DiscountEndUtc { get; set; }
        public bool HasDiscount(DateTime now) => DiscountPrice.HasValue && DiscountStartUtc <= now && DiscountEndUtc > now;
        public decimal CurrentPrice(DateTime now) => HasDiscount(now) ? DiscountPrice!.Value : Price;

        public bool IsHidden { get; set; }

        public bool IsDeleted { get; set; }
    }
}