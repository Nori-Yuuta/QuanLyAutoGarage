namespace AutoGarageMVC.Controllers;

using AutoGarageMVC.Models;
using AutoGarageMVC.Models.Entities;
using AutoGarageMVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Authorize]
public class PurchaseController : Controller
{
    private readonly AutoGarageDbContext _db;
    private readonly EmailSmsService _notify;
    private readonly ImageUploadService _img;

    public PurchaseController(AutoGarageDbContext db, EmailSmsService notify, ImageUploadService img)
    {
        _db = db;
        _notify = notify;
        _img = img;
    }

    [HttpGet]
    public IActionResult Track(int id)
    {
        var dep = _db.CarDepositBookings.Include(d => d.Car).FirstOrDefault(d => d.Id == id);
        if (dep == null) return NotFound();

        var email = User.Identity?.Name;
        var user = _db.Users.FirstOrDefault(u => u.Email == email);
        bool isAdmin = User.IsInRole("admin");

        if (!isAdmin && dep.UserId != user?.Id && !string.Equals(dep.Email, email, StringComparison.OrdinalIgnoreCase))
            return Forbid();

        // Tự động tính số tiền còn lại nếu chưa gán
        var carPrice = dep.Car?.PriceNumeric ?? 0;
        if (carPrice == 0 && !string.IsNullOrWhiteSpace(dep.Car?.Price))
        {
            var digits = new string(dep.Car.Price.Where(char.IsDigit).ToArray());
            decimal.TryParse(digits, out carPrice);
        }

        // Kiểm tra khách có hồ sơ bán xe cũ "Đồng ý bán" để bù trừ không
        if (dep.TradeInDeduction == 0 && user != null)
        {
            var approvedTradeIn = _db.TradeInValuations
                .Where(t => (t.UserId == user.Id || t.PhoneNumber == dep.PhoneNumber) && t.CustomerDecision == "Đồng ý bán" && t.EstimatedPrice > 0)
                .OrderByDescending(t => t.CreatedAt)
                .FirstOrDefault();
            if (approvedTradeIn?.EstimatedPrice != null)
            {
                dep.TradeInDeduction = approvedTradeIn.EstimatedPrice.Value;
                _db.SaveChanges();
            }
        }

        var remaining = Math.Max(0, carPrice - dep.DepositAmount - dep.TradeInDeduction);
        if (dep.RemainingAmount != remaining && !dep.RemainingPaid)
        {
            dep.RemainingAmount = remaining;
            _db.SaveChanges();
        }

        ViewBag.CarPrice = carPrice;
        ViewBag.IsAdmin = isAdmin;
        return View(dep);
    }

    [HttpPost]
    public async Task<IActionResult> SaveLegalInfo(
        int id,
        string paymentType,
        string ownerAddress,
        string registrationProvince,
        IFormFile? idFrontFile,
        IFormFile? idBackFile)
    {
        var dep = _db.CarDepositBookings.Include(d => d.Car).FirstOrDefault(d => d.Id == id);
        if (dep == null) return NotFound();

        var email = User.Identity?.Name;
        var user = _db.Users.FirstOrDefault(u => u.Email == email);
        if (!User.IsInRole("admin") && dep.UserId != user?.Id && !string.Equals(dep.Email, email, StringComparison.OrdinalIgnoreCase))
            return Forbid();

        if (idFrontFile is { Length: > 0 })
        {
            var frontUrl = await _img.SaveAsync(idFrontFile);
            if (frontUrl == null)
            {
                TempData["ToastType"] = "error";
                TempData["ToastTitle"] = "Ảnh mặt trước không hợp lệ";
                TempData["ToastMsg"] = "Chỉ chấp nhận ảnh JPG, PNG, WEBP tối đa 10MB!";
                return RedirectToAction("Track", new { id });
            }
            dep.IdCardFrontUrl = frontUrl;
        }

        if (idBackFile is { Length: > 0 })
        {
            var backUrl = await _img.SaveAsync(idBackFile);
            if (backUrl == null)
            {
                TempData["ToastType"] = "error";
                TempData["ToastTitle"] = "Ảnh mặt sau không hợp lệ";
                TempData["ToastMsg"] = "Chỉ chấp nhận ảnh JPG, PNG, WEBP tối đa 10MB!";
                return RedirectToAction("Track", new { id });
            }
            dep.IdCardBackUrl = backUrl;
        }

        if (string.IsNullOrWhiteSpace(dep.IdCardFrontUrl) || string.IsNullOrWhiteSpace(dep.IdCardBackUrl))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Thiếu ảnh CCCD";
            TempData["ToastMsg"] = "Vui lòng tải lên đầy đủ ảnh CCCD mặt trước và mặt sau!";
            return RedirectToAction("Track", new { id });
        }

        if (string.IsNullOrWhiteSpace(ownerAddress) || string.IsNullOrWhiteSpace(registrationProvince))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Thiếu thông tin pháp lý";
            TempData["ToastMsg"] = "Vui lòng nhập đầy đủ Địa chỉ hộ khẩu và Tỉnh/TP đăng ký biển số!";
            return RedirectToAction("Track", new { id });
        }

        dep.PaymentType = paymentType == "Trả góp ngân hàng" ? "Trả góp ngân hàng" : "Trả thẳng";
        dep.OwnerAddress = ownerAddress.Trim();
        dep.RegistrationProvince = registrationProvince.Trim();
        if (dep.PurchaseStep < 3) dep.PurchaseStep = 3;

        if (dep.UserId.HasValue)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = dep.UserId,
                Title = $"Hoàn tất hồ sơ pháp lý #{dep.DepositCode}",
                Content = $"Hồ sơ đứng tên xe {dep.CarName} (Hình thức: {dep.PaymentType}, đăng ký tại {dep.RegistrationProvince}) đã được ghi nhận.",
                Date = DateTime.Now
            });
        }
        _db.SaveChanges();

        await _notify.SendEmailAsync(dep.Email ?? email, $"[AutoGarage] Hồ sơ hợp đồng mua xe #{dep.DepositCode}",
            $"<p>Xin chào <strong>{dep.CustomerName}</strong>,</p><p>Hồ sơ pháp lý đứng tên xe <strong>{dep.CarName}</strong> (Hình thức: {dep.PaymentType}, Đăng ký tại: {dep.RegistrationProvince}) đã được cập nhật.</p>");

        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Đã lưu hồ sơ pháp lý";
        TempData["ToastMsg"] = dep.PaymentType == "Trả góp ngân hàng"
            ? "Hồ sơ đã chuyển sang Bước 3: Chọn ngân hàng & giải ngân trả góp."
            : "Hồ sơ đã chuyển sang Bước 3: Thanh toán phần còn lại.";
        return RedirectToAction("Track", new { id });
    }

    [HttpPost]
    public async Task<IActionResult> PayRemaining(int id, string? paymentType = null, string? bankName = null, int loanPercent = 70, int loanMonths = 60)
    {
        var dep = _db.CarDepositBookings.Include(d => d.Car).FirstOrDefault(d => d.Id == id);
        if (dep == null) return NotFound();

        var email = User.Identity?.Name;
        var user = _db.Users.FirstOrDefault(u => u.Email == email);
        if (!User.IsInRole("admin") && dep.UserId != user?.Id && !string.Equals(dep.Email, email, StringComparison.OrdinalIgnoreCase))
            return Forbid();

        if (!string.IsNullOrWhiteSpace(paymentType))
        {
            dep.PaymentType = paymentType == "Trả góp ngân hàng" ? "Trả góp ngân hàng" : "Trả thẳng";
        }
        if (dep.PaymentType == "Trả góp ngân hàng")
        {
            dep.BankName = string.IsNullOrWhiteSpace(bankName) ? "Vietcombank" : bankName.Trim();
            dep.LoanPercent = Math.Clamp(loanPercent, 20, 85);
            dep.LoanMonths = Math.Clamp(loanMonths, 12, 96);
        }

        dep.RemainingPaid = true;
        dep.PaymentStatus = "Đã thanh toán";
        if (dep.PurchaseStep < 4) dep.PurchaseStep = 4;

        var modeText = dep.PaymentType == "Trả góp ngân hàng"
            ? $"Hồ sơ vay {dep.LoanPercent}% ({dep.LoanMonths} tháng) qua ngân hàng {dep.BankName} đã được duyệt giải ngân"
            : $"Khoản thanh toán còn lại {dep.RemainingAmount:N0} ₫ đã được xác nhận";

        if (dep.UserId.HasValue)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = dep.UserId,
                Title = $"Hoàn tất tài chính xe #{dep.DepositCode}",
                Content = $"{modeText} cho xe {dep.CarName}. Showroom đang tiến hành đăng ký biển số & đăng kiểm.",
                Date = DateTime.Now
            });
        }
        _db.SaveChanges();

        await _notify.SendSmsOrZaloZnsAsync(dep.PhoneNumber, "Xác nhận hoàn tất thanh toán / giải ngân",
            $"AutoGarage xác nhận: {modeText} cho xe {dep.CarName}. Hồ sơ đang chuyển sang bước đăng ký biển số.");

        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = dep.PaymentType == "Trả góp ngân hàng" ? "Đã gửi hồ sơ & duyệt giải ngân!" : "Thanh toán hoàn tất!";
        TempData["ToastMsg"] = "Showroom đang tiến hành Xuất hóa đơn VAT, đóng trước bạ & bấm biển số cho bạn.";
        return RedirectToAction("Track", new { id });
    }
}
