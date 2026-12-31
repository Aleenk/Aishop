using System.ComponentModel.DataAnnotations;

namespace AIShop.Models
{
    public class CreateProductViewModel
    {
        [Required(ErrorMessage = "יש להזין שם מוצר")]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "יש להזין תיאור")]
        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "99999999.99",
            ErrorMessage = "יש להזין מחיר בין 0.01 ל־99,999,999.99")]
        public decimal Price { get; set; }

        [Range(0, int.MaxValue,
            ErrorMessage = "המלאי אינו יכול להיות שלילי")]
        public int StockQuantity { get; set; }

        [Required(ErrorMessage = "יש להזין מפרט")]
        [StringLength(4000)]
        public string Specifications { get; set; } = string.Empty;

        [Range(1, int.MaxValue,
            ErrorMessage = "יש לבחור קטגוריה")]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "יש לבחור תמונה")]
        public IFormFile? Image { get; set; }
    }
}