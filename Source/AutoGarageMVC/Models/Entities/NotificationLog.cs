namespace AutoGarageMVC.Models.Entities;

public class NotificationLog
{
    public int Id { get; set; }
    public string Channel { get; set; } = "Email"; // Email | SMS | Zalo ZNS
    public string Recipient { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Message { get; set; } = "";
    public string Status { get; set; } = "Đã gửi";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
