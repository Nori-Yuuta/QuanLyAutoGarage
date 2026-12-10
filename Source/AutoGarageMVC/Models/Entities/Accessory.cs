namespace AutoGarageMVC.Models.Entities;

public class Accessory
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";   // Nội thất | Ngoại thất | An toàn | Vận hành
    public string Price { get; set; } = "";
    public string? ImageUrl { get; set; }
    public string? Description { get; set; }
    public string? Material { get; set; }
    public string? Warranty { get; set; }
    public string? Compat { get; set; }          // lưu dạng "Toyota Camry,Honda CR-V,..."
    public string? Brand { get; set; }           // Thương hiệu / Hãng sản xuất
    public string? Origin { get; set; }          // Xuất xứ
    public string? Dimensions { get; set; }      // Kích thước / Quy cách
    public string? PowerOrCapacity { get; set; } // Công suất / Dung lượng / Hiệu năng
    public string? Installation { get; set; }    // Lắp đặt / Chuẩn kết nối
    public string? Features { get; set; }        // Tính năng & Tiêu chuẩn nổi bật
    public int Stock { get; set; } = 20;         // Tồn kho phụ kiện
    public string Status { get; set; } = "Còn hàng"; // Còn hàng | Đặt trước | Tạm hết hàng
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // Navigation property
    public List<OrderItem> OrderItems { get; set; } = new();
}
