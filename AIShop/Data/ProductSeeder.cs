using AIShop.Models;
using Microsoft.EntityFrameworkCore;

namespace AIShop.Data
{
    public static class ProductSeeder
    {
        public static async Task SeedAsync(
            ApplicationDbContext context)
        {
            var categories = await context.Categories
                .ToDictionaryAsync(
                    category => category.Name,
                    category => category.Id);

            var existingNames = await context.Products
                .Select(product => product.Name)
                .ToListAsync();

            var products = new List<Product>
            {
                CreateProduct(
                    "מחשב נייד ללימודים 14 אינץ׳",
                    "מחשב קומפקטי ללימודים ולעבודה יומיומית.",
                    2490m, 12,
                    "מסך: 14 אינץ׳; RAM: 8GB; אחסון: SSD 256GB",
                    categories["מחשבים ניידים"]),

                CreateProduct(
                    "מחשב נייד לעבודה 15.6 אינץ׳",
                    "מחשב לעבודה משרדית ולריבוי משימות.",
                    3290m, 10,
                    "מסך: 15.6 אינץ׳; RAM: 16GB; אחסון: SSD 512GB",
                    categories["מחשבים ניידים"]),

                CreateProduct(
                    "מחשב נייד לפיתוח 14 אינץ׳",
                    "מחשב לפיתוח תוכנה ולעבודה עם כמה יישומים.",
                    4590m, 7,
                    "מסך: 14 אינץ׳; RAM: 32GB; אחסון: SSD 1TB",
                    categories["מחשבים ניידים"]),

                CreateProduct(
                    "מחשב נייד לגיימינג 15.6 אינץ׳",
                    "מחשב עם כרטיס גרפי ייעודי.",
                    5490m, 5,
                    "מסך: 15.6 אינץ׳; RAM: 16GB; אחסון: SSD 1TB; כרטיס גרפי: ייעודי",
                    categories["מחשבים ניידים"]),

                CreateProduct(
                    "מחשב נייד מגע 13.3 אינץ׳",
                    "מחשב קל עם מסך מגע.",
                    3890m, 8,
                    "מסך: מגע 13.3 אינץ׳; RAM: 16GB; אחסון: SSD 512GB",
                    categories["מחשבים ניידים"]),

                CreateProduct(
                    "מחשב נייד עסקי 16 אינץ׳",
                    "מחשב בעל מסך גדול לעבודה.",
                    4890m, 6,
                    "מסך: 16 אינץ׳; RAM: 32GB; אחסון: SSD 1TB",
                    categories["מחשבים ניידים"]),

                CreateProduct(
                    "מחשב נייד בסיסי 15.6 אינץ׳",
                    "מחשב לגלישה, מסמכים ושימוש בסיסי.",
                    1790m, 0,
                    "מסך: 15.6 אינץ׳; RAM: 8GB; אחסון: SSD 256GB",
                    categories["מחשבים ניידים"]),

                CreateProduct(
                    "טלפון חכם קומפקטי 128GB",
                    "טלפון קומפקטי לשימוש יומיומי.",
                    1190m, 20,
                    "מסך: 6.1 אינץ׳; אחסון: 128GB; RAM: 6GB",
                    categories["טלפונים חכמים"]),

                CreateProduct(
                    "טלפון חכם 5G בנפח 256GB",
                    "טלפון עם קישוריות 5G ואחסון מורחב.",
                    1890m, 15,
                    "מסך: 6.5 אינץ׳; אחסון: 256GB; RAM: 8GB; רשת: 5G",
                    categories["טלפונים חכמים"]),

                CreateProduct(
                    "טלפון חכם לצילום 256GB",
                    "טלפון בעל מצלמה ראשית ברזולוציה גבוהה.",
                    2490m, 9,
                    "אחסון: 256GB; RAM: 8GB; מצלמה ראשית: 50MP",
                    categories["טלפונים חכמים"]),

                CreateProduct(
                    "טלפון חכם עם סוללה גדולה",
                    "טלפון בעל סוללה בקיבולת גבוהה.",
                    1490m, 18,
                    "אחסון: 128GB; RAM: 8GB; סוללה: 6000mAh",
                    categories["טלפונים חכמים"]),

                CreateProduct(
                    "טלפון חכם פרימיום 512GB",
                    "טלפון בעל נפח אחסון וזיכרון גדולים.",
                    3790m, 4,
                    "מסך: 6.7 אינץ׳; אחסון: 512GB; RAM: 12GB",
                    categories["טלפונים חכמים"]),

                CreateProduct(
                    "טלפון חכם בסיסי 64GB",
                    "טלפון לשיחות, הודעות ויישומים בסיסיים.",
                    690m, 0,
                    "מסך: 6.4 אינץ׳; אחסון: 64GB; RAM: 4GB",
                    categories["טלפונים חכמים"]),

                CreateProduct(
                    "אוזניות קשת אלחוטיות",
                    "אוזניות Bluetooth להאזנה יומיומית.",
                    249m, 25,
                    "חיבור: Bluetooth; מבנה: קשת; זמן האזנה: עד 30 שעות",
                    categories["אוזניות"]),

                CreateProduct(
                    "אוזניות קשת עם ביטול רעשים",
                    "אוזניות אלחוטיות עם ביטול רעשים פעיל.",
                    599m, 12,
                    "חיבור: Bluetooth; ביטול רעשים: פעיל; זמן האזנה: עד 35 שעות",
                    categories["אוזניות"]),

                CreateProduct(
                    "אוזניות כפתור אלחוטיות",
                    "אוזניות קטנות עם נרתיק טעינה.",
                    199m, 30,
                    "חיבור: Bluetooth; מבנה: תוך אוזן; נרתיק טעינה: כלול",
                    categories["אוזניות"]),

                CreateProduct(
                    "אוזניות ספורט אלחוטיות",
                    "אוזניות עם וו אחיזה לפעילות ספורטיבית.",
                    299m, 16,
                    "חיבור: Bluetooth; וו אחיזה: כלול; עמידות למים: IPX4",
                    categories["אוזניות"]),

                CreateProduct(
                    "אוזניות גיימינג עם מיקרופון",
                    "אוזניות חוטיות למשחקים ולשיחות.",
                    349m, 14,
                    "חיבור: USB; מבנה: קשת; מיקרופון: כלול",
                    categories["אוזניות"]),

                CreateProduct(
                    "אוזניות חוטיות לשיחות",
                    "אוזניות קלות עם מיקרופון מובנה.",
                    89m, 22,
                    "חיבור: 3.5mm; מיקרופון: כלול; מבנה: תוך אוזן",
                    categories["אוזניות"]),

                CreateProduct(
                    "עכבר אלחוטי ארגונומי",
                    "עכבר אלחוטי לעבודה יומיומית.",
                    129m, 35,
                    "חיבור: מקלט USB; רזולוציה: 1600 DPI; כפתורים: 6",
                    categories["אביזרים"]),

                CreateProduct(
                    "מקלדת אלחוטית מלאה",
                    "מקלדת מלאה עם מקשים בעברית ובאנגלית.",
                    179m, 24,
                    "חיבור: מקלט USB; שפות: עברית ואנגלית; לוח מספרים: כלול",
                    categories["אביזרים"]),

                CreateProduct(
                    "תחנת חיבור USB-C",
                    "רכזת לחיבור מסך ואביזרים.",
                    229m, 18,
                    "כניסה: USB-C; יציאות: HDMI, USB-A וקורא כרטיסים",
                    categories["אביזרים"]),

                CreateProduct(
                    "מטען קיר USB-C בהספק 65W",
                    "מטען עם תמיכה בטעינת USB Power Delivery.",
                    149m, 28,
                    "הספק מרבי: 65W; חיבור: USB-C; תקן: USB-PD",
                    categories["אביזרים"]),

                CreateProduct(
                    "כונן SSD חיצוני 1TB",
                    "כונן אחסון נייד לחיבור USB.",
                    399m, 11,
                    "נפח: 1TB; סוג: SSD; חיבור: USB-C",
                    categories["אביזרים"]),

                CreateProduct(
                    "תיק מרופד למחשב 15.6 אינץ׳",
                    "תיק נשיאה למחשב ולאביזרים.",
                    159m, 20,
                    "התאמה למחשב: עד 15.6 אינץ׳; ריפוד: כלול; תא אביזרים: כלול",
                    categories["אביזרים"])
            };

            foreach (var product in products)
            {
                if (!existingNames.Contains(product.Name))
                {
                    context.Products.Add(product);
                }
            }

            await context.SaveChangesAsync();
        }

        private static Product CreateProduct(
            string name,
            string description,
            decimal price,
            int stock,
            string specifications,
            int categoryId)
        {
            return new Product
            {
                Name = name,
                Description = description,
                Price = price,
                StockQuantity = stock,
                Specifications = specifications,
                CategoryId = categoryId,
                ImageUrl = "/images/product-placeholder.svg",
                IsHidden = false,
                IsDeleted = false
            };
        }
    }
}