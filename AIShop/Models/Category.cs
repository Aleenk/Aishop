using System.ComponentModel.DataAnnotations;

namespace AIShop.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "יש להזין שם קטגוריה")]
        [StringLength(100, ErrorMessage = "שם הקטגוריה מוגבל ל־100 תווים")]
        public string Name { get; set; } = string.Empty;
    }
}