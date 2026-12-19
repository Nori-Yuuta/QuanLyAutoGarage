namespace AutoGarageMVC.Models.Entities;

public class CarDepositBooking
{
    public int Id { get; set; }
    public string DepositCode { get; set; } = ""; // Mã cọc: DCxxxxxx
    public int? CarId { get; set; }
    public virtual Car? Car { get; set; }
    public int? UserId { get; set; }
    public virtual User? User { get; set; }

    public string CustomerName { get; set; } = "";
    public string PhoneNumber { get; set; } = "";
    public string? Email { get; set; }
    public string CarName { get; set; } = "";
    public string? CarColor { get; set; }
    public decimal DepositAmount { get; set; } = 20_000_000; // Tiền đặt cọc (mặc định 20 triệu hoặc tùy chọn)
    public string PaymentMethod { get; set; } = "QR_TRANSFER"; // QR_TRANSFER, VNPAY, MOMO
    public string PaymentStatus { get; set; } = "Chờ thanh toán"; // Chờ thanh toán, Đã thanh toán, Đã xác nhận giữ xe, Đã hoàn cọc
    public string? TransactionRef { get; set; } // Mã giao dịch ngân hàng / cổng TT
    public string? Note { get; set; }

    // Thủ tục mua xe 5 bước (Đặt cọc -> Ký HĐ & Hồ sơ -> Thanh toán đợt 2 -> Đăng ký biển số -> Bàn giao)
    public int PurchaseStep { get; set; } = 1;
    public string? PaymentType { get; set; } = "Trả thẳng"; // Trả thẳng | Trả góp ngân hàng
    public string? OwnerIdCard { get; set; } // Số CCCD/CMND chủ xe
    public string? IdCardFrontUrl { get; set; } // Ảnh CCCD mặt trước
    public string? IdCardBackUrl { get; set; } // Ảnh CCCD mặt sau
    public string? BankName { get; set; } // Ngân hàng vay trả góp
    public int LoanPercent { get; set; } = 70; // Tỷ lệ vay (%)
    public int LoanMonths { get; set; } = 60; // Kỳ hạn vay (tháng)
    public string? OwnerAddress { get; set; } // Hộ khẩu / Địa chỉ đăng ký biển số
    public string? RegistrationProvince { get; set; } // Tỉnh/TP đăng ký
    public string? AssignedVin { get; set; } // Số VIN xe vật lý đã gán
    public string? LicensePlateAssigned { get; set; } // Biển số xe đã bấm
    public decimal RemainingAmount { get; set; } // Số tiền còn lại cần thanh toán
    public bool RemainingPaid { get; set; } = false;
    public decimal TradeInDeduction { get; set; } = 0; // Khấu trừ thu cũ đổi mới
    public DateTime? DeliveryDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
