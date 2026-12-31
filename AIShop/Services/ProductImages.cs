using Microsoft.AspNetCore.Hosting;
namespace AIShop.Services;
public class ProductImages(IWebHostEnvironment _environment)
{
    public async Task<(string? Url, string? Error)>
        SaveAsync(IFormFile? image)
    {
        if (image == null || image.Length == 0)
        {
            return (null, "יש לבחור קובץ תמונה שאינו ריק.");
        }

        if (image.Length > 5 * 1024 * 1024)
        {
            return (null, "גודל התמונה המרבי הוא 5MB.");
        }

        using var memory = new MemoryStream();

        await image.CopyToAsync(memory);

        byte[] bytes = memory.ToArray();

        bool isPng =
            bytes.Length >= 8 &&
            bytes[0] == 137 &&
            bytes[1] == 80 &&
            bytes[2] == 78 &&
            bytes[3] == 71 &&
            bytes[4] == 13 &&
            bytes[5] == 10 &&
            bytes[6] == 26 &&
            bytes[7] == 10;

        bool isJpeg =
            bytes.Length >= 3 &&
            bytes[0] == 255 &&
            bytes[1] == 216 &&
            bytes[2] == 255;

        if (!isPng && !isJpeg)
        {
            return (
                null,
                "יש להעלות תמונה בפורמט PNG או JPG.");
        }

        string extension = isPng ? ".png" : ".jpg";

        string fileName =
            Guid.NewGuid().ToString("N") + extension;

        string directory = Path.Combine(
            _environment.WebRootPath,
            "images",
            "products");

        Directory.CreateDirectory(directory);

        string filePath =
            Path.Combine(directory, fileName);

        await System.IO.File.WriteAllBytesAsync(
            filePath, bytes);

        return (
            "/images/products/" + fileName,
            null);
    }

}