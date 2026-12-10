namespace AutoGarageMVC.Models.Entities;

public class Dealer
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string City { get; set; } = "";
    public string Address { get; set; } = "";
    public string Phone { get; set; } = "";
    public string WorkingHours { get; set; } = "08:00 - 18:00 (Thứ 2 - CN)";
    public double Latitude { get; set; } = 10.7769;
    public double Longitude { get; set; } = 106.7009;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
