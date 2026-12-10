namespace AutoGarageMVC.Models.ViewModels;

using AutoGarageMVC.Models.Entities;
using System.ComponentModel.DataAnnotations;

public class ProfileVM
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Họ và tên từ 2 đến 100 ký tự")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
    [RegularExpression(@"^(0[3|5|7|8|9])[0-9]{8}$", ErrorMessage = "Số điện thoại không hợp lệ (gồm 10 số, đầu số 03, 05, 07, 08, 09)")]
    public string Phone { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập Email")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    public string Email { get; set; } = "";

    public string? OldPassword { get; set; }
    public string? NewPassword { get; set; }
    public string? ConfirmPassword { get; set; }

    public List<Order> Orders { get; set; } = new();
    public List<Notification> Notifications { get; set; } = new();
    public List<CarDepositBooking> Deposits { get; set; } = new();
    public List<TestDriveBooking> TestDrives { get; set; } = new();
    public List<ServiceAppointment> ServiceAppointments { get; set; } = new();
    public List<TradeInValuation> TradeIns { get; set; } = new();
    public List<WishlistDisplayVM> Wishlist { get; set; } = new();
}

public class WishlistDisplayVM
{
    public int Id { get; set; }
    public string ItemType { get; set; } = "car";
    public int ItemId { get; set; }
    public string Name { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string Price { get; set; } = "";
    public string? ImageUrl { get; set; }
}
