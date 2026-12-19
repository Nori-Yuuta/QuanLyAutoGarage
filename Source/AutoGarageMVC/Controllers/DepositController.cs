namespace AutoGarageMVC.Controllers;

using AutoGarageMVC.Models;
using AutoGarageMVC.Models.Entities;
using AutoGarageMVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

public class DepositController : Controller
{
    private readonly AutoGarageDbContext _db;
    private readonly EmailSmsService _notify;

    public DepositController(AutoGarageDbContext db, EmailSmsService notify)
    {
        _db = db;
        _notify = notify;
    }

    // 10. ĐẶT CỌC GIỮ XE TRỰC TUYẾN (ONLINE CAR DEPOSIT)
    [HttpGet]
    public IActionResult Index(int? carId, string? color, string? note, string? dealer)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Yêu cầu đăng nhập";
            TempData["ToastMsg"] = "Vui lòng đăng nhập hoặc đăng ký tài khoản để đặt cọc mua xe!";
            var retUrl = carId.HasValue ? $"/Deposit?carId={carId.Value}" : "/Deposit";
            return RedirectToAction("Login", "Auth", new { returnUrl = retUrl });
        }

        var allCars = _db.Cars.OrderBy(c => c.Brand).ThenBy(c => c.Name).ToList();
        ViewBag.AllCars = allCars;
        ViewBag.SelectedCar = carId.HasValue ? allCars.FirstOrDefault(c => c.Id == carId.Value) : allCars.FirstOrDefault();
        ViewBag.SelectedColor = color;
        ViewBag.PreNote = note;
        ViewBag.SelectedDealer = dealer;

        var userEmail = User.Identity?.Name;
        var user = !string.IsNullOrEmpty(userEmail) ? _db.Users.FirstOrDefault(u => u.Email == userEmail) : null;
        ViewBag.CustomerUser = user;

        return View();
    }

    [HttpPost]
    public async Task<IActionResult> CreateDeposit(CarDepositBooking model, string? dealerName)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Yêu cầu đăng nhập";
            TempData["ToastMsg"] = "Vui lòng đăng nhập hoặc đăng ký tài khoản để đặt cọc mua xe!";
            var retUrl = model.CarId.HasValue ? $"/Deposit?carId={model.CarId.Value}" : "/Deposit";
            return RedirectToAction("Login", "Auth", new { returnUrl = retUrl });
        }

        if (string.IsNullOrWhiteSpace(model.CustomerName) || string.IsNullOrWhiteSpace(model.PhoneNumber))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Thiếu thông tin";
            TempData["ToastMsg"] = "Vui lòng nhập Họ tên và Số điện thoại người đặt cọc!";
            return RedirectToAction("Index", new { carId = model.CarId });
        }

        // Kiểm tra định dạng số điện thoại Việt Nam
        var phoneClean = model.PhoneNumber.Trim().Replace(" ", "").Replace(".", "").Replace("-", "");
        if (!System.Text.RegularExpressions.Regex.IsMatch(phoneClean, @"^0[35789][0-9]{8}$"))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Số điện thoại không hợp lệ";
            TempData["ToastMsg"] = "Vui lòng nhập số điện thoại hợp lệ (10 số, bắt đầu bằng 03, 05, 07, 08, 09)!";
            return RedirectToAction("Index", new { carId = model.CarId });
        }
        model.PhoneNumber = phoneClean;

        // Kiểm tra số tiền cọc tối thiểu (Quy định tối thiểu 5 triệu VNĐ)
        if (model.DepositAmount < 5_000_000)
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Số tiền cọc chưa đủ định mức";
            TempData["ToastMsg"] = "Số tiền đặt cọc giữ xe tối thiểu theo quy định là 5.000.000 ₫!";
            return RedirectToAction("Index", new { carId = model.CarId });
        }

        var car = model.CarId.HasValue ? _db.Cars.Find(model.CarId.Value) : null;
        if (car == null)
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Xe không tồn tại";
            TempData["ToastMsg"] = "Vui lòng chọn mẫu xe hợp lệ muốn đặt cọc giữ chỗ!";
            return RedirectToAction("Index");
        }

        var userEmail = User.Identity?.Name;
        var user = !string.IsNullOrEmpty(userEmail) ? _db.Users.FirstOrDefault(u => u.Email == userEmail) : null;

        var depositCode = "DC" + DateTime.Now.ToString("yyMMdd") + new Random().Next(1000, 9999);

        model.DepositCode = depositCode;
        model.UserId = user?.Id;
        model.CarName = car != null ? $"{car.Name} ({car.Brand})" : "Mẫu xe đặt cọc";
        if (!string.IsNullOrWhiteSpace(dealerName))
        {
            model.Note = string.IsNullOrWhiteSpace(model.Note)
                ? $"[Đại lý nhận xe: {dealerName}]"
                : $"[Đại lý nhận xe: {dealerName}] {model.Note}";
        }
        model.PaymentStatus = "Chờ thanh toán";
        model.CreatedAt = DateTime.Now;

        _db.CarDepositBookings.Add(model);

        // Cập nhật tồn kho xe & tự động chuyển sang "Đặt trước" nếu còn dưới 3 xe
        if (car != null)
        {
            car.Stock = Math.Max(0, car.Stock - 1);
            car.Status = car.Stock == 0 ? "Tạm hết hàng" : (car.Stock < 3 ? "Đặt trước" : "Sẵn sàng giao");
        }

        // Tự động đẩy vào Lead tiềm năng phân hệ Quản trị CRM
        _db.CustomerLeads.Add(new CustomerLead
        {
            FullName = model.CustomerName,
            PhoneNumber = model.PhoneNumber,
            Email = model.Email,
            LeadSource = "Đặt cọc giữ xe trực tuyến",
            InterestedCarOrService = $"{model.CarName} (Cọc: {model.DepositAmount:N0} ₫)",
            Stage = "Đàm phán",
            Notes = $"Mã cọc: {depositCode}. Phương thức: {model.PaymentMethod}. Yêu cầu: {model.Note}",
            ExpectedValue = model.DepositAmount,
            CreatedAt = DateTime.Now
        });

        _db.SaveChanges();

        await _notify.SendEmailAsync(model.Email ?? user?.Email, $"[AutoGarage] Xác nhận đặt cọc giữ xe #{depositCode}",
            $"<p>Xin chào <strong>{model.CustomerName}</strong>,</p><p>Hồ sơ đặt cọc giữ xe <strong>{model.CarName}</strong> với số tiền <strong>{model.DepositAmount:N0} ₫</strong> (Mã cọc: <strong>{depositCode}</strong>) đã được khởi tạo.</p>");
        await _notify.SendSmsOrZaloZnsAsync(model.PhoneNumber, "Đặt cọc giữ xe AutoGarage",
            $"AutoGarage đã ghi nhận hồ sơ đặt cọc xe {model.CarName} ({model.DepositAmount:N0} đ), mã cọc: {depositCode}.");

        return RedirectToAction("Gateway", "Payment", new { type = "deposit", code = depositCode });
    }

    [HttpGet]
    public IActionResult Payment(string depositCode)
    {
        var deposit = _db.CarDepositBookings.FirstOrDefault(d => d.DepositCode == depositCode);
        if (deposit == null) return NotFound();

        return View(deposit);
    }

    [Authorize(Roles = "admin")]
    [HttpPost]
    public IActionResult ConfirmPaymentSuccess(string depositCode, string? transactionRef)
    {
        var deposit = _db.CarDepositBookings.FirstOrDefault(d => d.DepositCode == depositCode);
        if (deposit != null)
        {
            deposit.PaymentStatus = "Đã thanh toán";
            deposit.TransactionRef = !string.IsNullOrWhiteSpace(transactionRef) ? transactionRef : "BANK-" + DateTime.Now.Ticks.ToString().Substring(10);
            _db.SaveChanges();

            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "Đặt cọc thành công!";
            TempData["ToastMsg"] = $"Đã nhận đặt cọc mã {deposit.DepositCode} cho mẫu xe {deposit.CarName}. AutoGarage đã khóa giữ xe cho quý khách!";
        }

        return RedirectToAction("Payment", new { depositCode = depositCode });
    }
}
