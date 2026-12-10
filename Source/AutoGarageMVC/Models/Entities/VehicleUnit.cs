namespace AutoGarageMVC.Models.Entities;

public class VehicleUnit
{
    public int Id { get; set; }
    public int CarId { get; set; }
    public virtual Car? Car { get; set; }
    public int? DealerId { get; set; }
    public virtual Dealer? Dealer { get; set; }
    public int? CarDepositBookingId { get; set; }
    public virtual CarDepositBooking? CarDepositBooking { get; set; }

    public string VinNumber { get; set; } = "";
    public string? EngineNumber { get; set; }
    public string ExteriorColor { get; set; } = "Trắng Ngọc Trai";
    public string InteriorColor { get; set; } = "Đen Da Cao Cấp";
    public string Status { get; set; } = "Sẵn sàng giao"; // Sẵn sàng giao | Đã giữ chỗ | Đã bán
    public string? Note { get; set; }
    public DateTime ArrivalDate { get; set; } = DateTime.Now;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
