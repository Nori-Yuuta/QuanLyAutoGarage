namespace AutoGarageMVC.Models.Entities;

public class Car
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Brand { get; set; } = "";
    public string Price { get; set; } = "";
    public decimal PriceNumeric { get; set; }
    public string? ImageUrl { get; set; }
    public int Year { get; set; }
    public string? Engine { get; set; }
    public string? Fuel { get; set; }
    public int? Seats { get; set; }
    public string? Transmission { get; set; }
    public string? Origin { get; set; }
    public string? Power { get; set; }           // Công suất cực đại
    public string? Torque { get; set; }          // Mô-men xoắn cực đại
    public string? Drivetrain { get; set; }      // Hệ dẫn động (FWD / RWD / 4WD)
    public string? Dimensions { get; set; }      // Dài x Rộng x Cao (mm)
    public string? Wheelbase { get; set; }       // Chiều dài cơ sở (mm)
    public string? GroundClearance { get; set; } // Khoảng sáng gầm (mm)
    public string? FuelConsumption { get; set; } // Mức tiêu thụ nhiên liệu
    public string? SafetyFeatures { get; set; }  // Hệ thống an toàn & ADAS
    public string? Description { get; set; }
    public int Stock { get; set; } = 5; // Số lượng xe sẵn có tại đại lý
    public string Status { get; set; } = "Sẵn sàng giao"; // Sẵn sàng giao | Đặt trước | Tạm hết hàng
    public string? VinPrefix { get; set; } // Mã lô khung VIN chuẩn Ford DMS
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // Navigation properties
    public List<TestDriveBooking> TestDriveBookings { get; set; } = new();
    public List<CarDepositBooking> CarDepositBookings { get; set; } = new();
}
