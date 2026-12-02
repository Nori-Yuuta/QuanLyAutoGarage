namespace AutoGarageMVC.Models.ViewModels;

using System.ComponentModel.DataAnnotations;

public class CheckoutVM
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên người nhận")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Họ và tên từ 2 đến 100 ký tự")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại người nhận")]
    [RegularExpression(@"^(0[3|5|7|8|9])[0-9]{8}$", ErrorMessage = "Số điện thoại nhận hàng không hợp lệ (gồm 10 số, đầu số 03, 05, 07, 08, 09)")]
    public string Phone { get; set; } = "";

    [EmailAddress(ErrorMessage = "Email không đúng định dạng")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn Tỉnh / Thành phố")]
    public string Province { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập Quận / Huyện")]
    public string District { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ chi tiết")]
    [StringLength(250, MinimumLength = 5, ErrorMessage = "Địa chỉ nhận hàng tối thiểu 5 ký tự")]
    public string Address { get; set; } = "";

    public string? Note { get; set; }
    public string Payment { get; set; } = "cod";
    public string? Coupon { get; set; }
}
