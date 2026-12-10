namespace AutoGarageMVC.Models.Entities;

public class ProductReview
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public virtual User? User { get; set; }
    public string ReviewerName { get; set; } = "";
    public string ItemType { get; set; } = "car"; // car | acc
    public int ItemId { get; set; }
    public int Rating { get; set; } = 5; // 1 - 5 sao
    public string Comment { get; set; } = "";
    public bool IsApproved { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
