namespace AutoGarageMVC.Models.Entities;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";      // unique
    public string Phone { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "customer"; // customer | admin
    public bool EmailVerified { get; set; } = true;
    public string? EmailOtpCode { get; set; }
    public DateTime? EmailOtpExpiry { get; set; }
    public string? ResetOtpCode { get; set; }
    public DateTime? ResetOtpExpiry { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // Navigation properties
    public List<Order> Orders { get; set; } = new();
    public List<ChatMessage> ChatMessages { get; set; } = new();
    public List<News> NewsArticles { get; set; } = new();
    public List<Notification> Notifications { get; set; } = new();
    public List<TestDriveBooking> TestDriveBookings { get; set; } = new();
    public List<ServiceAppointment> ServiceAppointments { get; set; } = new();
    public List<TradeInValuation> TradeInValuations { get; set; } = new();
    public List<CarDepositBooking> CarDepositBookings { get; set; } = new();
    public List<ProductReview> ProductReviews { get; set; } = new();
    public List<WishlistItem> WishlistItems { get; set; } = new();
}
