namespace AutoGarageMVC.Services;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using System.IO;

public class ImageUploadService
{
    private readonly IWebHostEnvironment _env;
    public ImageUploadService(IWebHostEnvironment env) => _env = env;

    public async Task<string?> SaveAsync(IFormFile? file, string subFolder = "uploads")
    {
        if (file == null || file.Length == 0) return null;

        // Giới hạn kích thước tối đa 10MB
        if (file.Length > 10 * 1024 * 1024)
        {
            return null;
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowedExts = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif", ".jfif", ".bmp" };
        if (!allowedExts.Contains(ext))
        {
            return null;
        }

        // Lưu bản sao vật lý vào wwwroot/uploads (tương thích đường dẫn tĩnh)
        var folder = Path.Combine(_env.WebRootPath, subFolder);
        Directory.CreateDirectory(folder);
        var name = $"{Guid.NewGuid():N}{ext}";
        var path = Path.Combine(folder, name);

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        var bytes = ms.ToArray();
        await File.WriteAllBytesAsync(path, bytes);

        // Trả về Data URI (base64) để ảnh nằm trực tiếp trong CSDL, mang sang máy khác vẫn hiển thị đầy đủ
        var mime = ext switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            ".bmp" => "image/bmp",
            _ => "image/jpeg"
        };
        return $"data:{mime};base64,{Convert.ToBase64String(bytes)}";
    }
}
