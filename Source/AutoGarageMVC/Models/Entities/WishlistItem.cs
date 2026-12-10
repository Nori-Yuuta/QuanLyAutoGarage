namespace AutoGarageMVC.Models.Entities;

public class WishlistItem
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public virtual User? User { get; set; }
    public string ItemType { get; set; } = "car"; // car | acc
    public int ItemId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
