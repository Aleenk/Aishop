using AIShop.Models;
using Microsoft.EntityFrameworkCore;

namespace AIShop.Data
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync(
            ApplicationDbContext context)
        {
            string[] categoryNames =
            {
                "מחשבים ניידים",
                "טלפונים חכמים",
                "אוזניות",
                "אביזרים"
            };

            if (await context.Categories.AnyAsync()) return;

            var existingNames = await context.Categories
                .Select(category => category.Name)
                .ToListAsync();

            foreach (string name in categoryNames)
            {
                if (!existingNames.Contains(name))
                {
                    context.Categories.Add(new Category
                    {
                        Name = name
                    });
                }
            }

            await context.SaveChangesAsync();
            await ProductSeeder.SeedAsync(context);

            int total = await context.Categories.CountAsync();

            Console.WriteLine(
                $"Category setup completed. Total categories: {total}");
        }
    }
}