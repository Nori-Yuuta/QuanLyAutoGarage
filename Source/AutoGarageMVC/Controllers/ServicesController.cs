namespace AutoGarageMVC.Controllers;

using AutoGarageMVC.Models;
using AutoGarageMVC.Models.Entities;
using AutoGarageMVC.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class ServicesController : Controller
{
    private readonly AutoGarageDbContext _db;
    private readonly ImageUploadService _img;
    private readonly EmailSmsService _notify;

    public ServicesController(AutoGarageDbContext db, ImageUploadService img, EmailSmsService notify)
    {
        _db = db;
        _img = img;
        _notify = notify;
    }

    // ==========================================
    // 6. ĐẶT LỊCH BẢO DƯỠNG / SỬA CHỮA
    // ==========================================
    [HttpGet]
    public IActionResult Appointment()
    {
        var userEmail = User.Identity?.Name;
        var user = !string.IsNullOrEmpty(userEmail) ? _db.Users.FirstOrDefault(u => u.Email == userEmail) : null;
        ViewBag.CustomerUser = user;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> BookAppointment(ServiceAppointment appointment, string? otherServiceDetail = null)
    {
        if (appointment.ServicePackage == "Khác")
        {
            if (string.IsNullOrWhiteSpace(otherServiceDetail))
            {
                TempData["ToastType"] = "error";
                TempData["ToastTitle"] = "Thiếu thông tin dịch vụ";
                TempData["ToastMsg"] = "Vui lòng nhập hạng mục bạn muốn sửa chữa ở mục Khác!";
                return RedirectToAction("Appointment");
            }
            appointment.ServicePackage = $"Khác: {otherServiceDetail.Trim()}";
        }

        if (string.IsNullOrWhiteSpace(appointment.CustomerName) || 
            string.IsNullOrWhiteSpace(appointment.PhoneNumber) || 
            string.IsNullOrWhiteSpace(appointment.LicensePlate))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Thiếu thông tin";
            TempData["ToastMsg"] = "Vui lòng nhập đầy đủ Họ tên, Số điện thoại và Biển số xe!";
            return RedirectToAction("Appointment");
        }

        // Kiểm tra số điện thoại
        var phoneClean = appointment.PhoneNumber.Trim().Replace(" ", "").Replace(".", "").Replace("-", "");
        if (!System.Text.RegularExpressions.Regex.IsMatch(phoneClean, @"^(0[3|5|7|8|9])[0-9]{8}$"))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Số điện thoại không hợp lệ";
            TempData["ToastMsg"] = "Vui lòng nhập đúng số điện thoại (10 chữ số, bắt đầu bằng 03, 05, 07, 08, 09)!";
            return RedirectToAction("Appointment");
        }
        appointment.PhoneNumber = phoneClean;

        // Chuẩn hóa và kiểm tra biển số xe (tối thiểu 6 ký tự)
        var plateClean = appointment.LicensePlate.Trim().ToUpper();
        if (plateClean.Length < 6 || plateClean.Length > 15)
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Biển số xe không hợp lệ";
            TempData["ToastMsg"] = "Vui lòng nhập đúng định dạng biển số xe (Ví dụ: 30A-123.45 hoặc 51H-9999)!";
            return RedirectToAction("Appointment");
        }
        appointment.LicensePlate = plateClean;

        // Kiểm tra ngày hẹn bảo dưỡng không được chọn ngày trong quá khứ
        if (appointment.AppointmentDate.Date < DateTime.Today)
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Ngày hẹn không hợp lệ";
            TempData["ToastMsg"] = "Ngày đưa xe đến Garage phải từ ngày hôm nay trở đi!";
            return RedirectToAction("Appointment");
        }

        var userEmail = User.Identity?.Name;
        var user = !string.IsNullOrEmpty(userEmail) ? _db.Users.FirstOrDefault(u => u.Email == userEmail) : null;
        appointment.UserId = user?.Id;
        appointment.CreatedAt = DateTime.Now;
        appointment.Status = "Chờ tiếp nhận";

        _db.ServiceAppointments.Add(appointment);

        // Tự động thêm vào luồng Khách hàng tiềm năng (Leads) của Garage
        _db.CustomerLeads.Add(new CustomerLead
        {
            FullName = appointment.CustomerName,
            PhoneNumber = appointment.PhoneNumber,
            LeadSource = "Đặt lịch bảo dưỡng",
            InterestedCarOrService = $"{appointment.ServicePackage} ({appointment.LicensePlate} - {appointment.CarBrandAndModel})",
            Stage = "Mới tiếp nhận",
            Notes = $"Khung giờ: {appointment.AppointmentDate:dd/MM/yyyy} ({appointment.TimeSlot}). Yêu cầu: {appointment.CustomerNotes}",
            CreatedAt = DateTime.Now
        });

        _db.SaveChanges();

        await _notify.SendSmsOrZaloZnsAsync(appointment.PhoneNumber, "Xác nhận lịch bảo dưỡng AutoGarage",
            $"AutoGarage đã ghi nhận lịch bảo dưỡng xe {appointment.LicensePlate} ngày {appointment.AppointmentDate:dd/MM/yyyy} ({appointment.TimeSlot}).");
        if (user != null)
        {
            await _notify.SendEmailAsync(user.Email, $"[AutoGarage] Xác nhận lịch bảo dưỡng xe {appointment.LicensePlate}",
                $"<p>Xin chào <strong>{appointment.CustomerName}</strong>,</p><p>Lịch bảo dưỡng gói <strong>{appointment.ServicePackage}</strong> cho xe <strong>{appointment.LicensePlate}</strong> vào ngày <strong>{appointment.AppointmentDate:dd/MM/yyyy} ({appointment.TimeSlot})</strong> đã được ghi nhận.</p>");
        }

        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Đặt lịch thành công!";
        TempData["ToastMsg"] = $"AutoGarage đã ghi nhận lịch bảo dưỡng xe biển số {appointment.LicensePlate} vào ngày {appointment.AppointmentDate:dd/MM/yyyy}. Cố vấn dịch vụ sẽ gọi xác nhận ngay!";

        return RedirectToAction("Appointment");
    }

    // ==========================================
    // 7. ĐỊNH GIÁ XE CŨ & THU CŨ ĐỔI MỚI (TRADE-IN)
    // ==========================================
    [HttpGet]
    public IActionResult Valuation()
    {
        var userEmail = User.Identity?.Name;
        var user = !string.IsNullOrEmpty(userEmail) ? _db.Users.FirstOrDefault(u => u.Email == userEmail) : null;
        ViewBag.CustomerUser = user;
        ViewBag.NewCars = _db.Cars.AsNoTracking().OrderBy(c => c.Name).ToList();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> SubmitValuation(TradeInValuation model, IFormFile? carPhoto)
    {
        if (string.IsNullOrWhiteSpace(model.CustomerName) || 
            string.IsNullOrWhiteSpace(model.PhoneNumber) || 
            string.IsNullOrWhiteSpace(model.CurrentBrand) || 
            string.IsNullOrWhiteSpace(model.CurrentModel))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Thiếu thông tin";
            TempData["ToastMsg"] = "Vui lòng nhập đầy đủ họ tên, số điện thoại, hãng xe và mẫu xe hiện tại!";
            return RedirectToAction("Valuation");
        }

        // Kiểm tra số điện thoại
        var phoneClean = model.PhoneNumber.Trim().Replace(" ", "").Replace(".", "").Replace("-", "");
        if (!System.Text.RegularExpressions.Regex.IsMatch(phoneClean, @"^(0[3|5|7|8|9])[0-9]{8}$"))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Số điện thoại không hợp lệ";
            TempData["ToastMsg"] = "Vui lòng nhập số điện thoại gồm 10 chữ số hợp lệ!";
            return RedirectToAction("Valuation");
        }
        model.PhoneNumber = phoneClean;

        // Kiểm tra năm sản xuất xe
        var currentYear = DateTime.Now.Year;
        if (model.ManufactureYear < 1990 || model.ManufactureYear > currentYear + 1)
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Năm sản xuất không hợp lệ";
            TempData["ToastMsg"] = $"Năm sản xuất của xe phải nằm trong khoảng từ năm 1990 đến năm {currentYear + 1}!";
            return RedirectToAction("Valuation");
        }

        // Kiểm tra số km đã đi (ODO)
        if (model.MileageKm < 0 || model.MileageKm > 1_500_000)
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Số ODO không hợp lệ";
            TempData["ToastMsg"] = "Số km đã đi (ODO) phải lớn hơn hoặc bằng 0 và không vượt quá 1.500.000 km!";
            return RedirectToAction("Valuation");
        }

        // Kiểm tra file ảnh tải lên nếu có
        if (carPhoto != null)
        {
            var ext = Path.GetExtension(carPhoto.FileName).ToLowerInvariant();
            var allowedExts = new[] { ".jpg", ".jpeg", ".png", ".webp", ".jfif" };
            if (!allowedExts.Contains(ext))
            {
                TempData["ToastType"] = "error";
                TempData["ToastTitle"] = "Định dạng ảnh không hỗ trợ";
                TempData["ToastMsg"] = "Vui lòng tải lên ảnh xe ở định dạng JPG, PNG hoặc WEBP!";
                return RedirectToAction("Valuation");
            }
            if (carPhoto.Length > 8 * 1024 * 1024)
            {
                TempData["ToastType"] = "error";
                TempData["ToastTitle"] = "Ảnh quá dung lượng";
                TempData["ToastMsg"] = "Kích thước ảnh xe không được vượt quá 8MB!";
                return RedirectToAction("Valuation");
            }

            var uploadedPath = await _img.SaveAsync(carPhoto);
            if (uploadedPath != null) model.ImageUrl = uploadedPath;
        }

        var userEmail = User.Identity?.Name;
        var user = !string.IsNullOrEmpty(userEmail) ? _db.Users.FirstOrDefault(u => u.Email == userEmail) : null;
        model.UserId = user?.Id;
        model.CreatedAt = DateTime.Now;
        model.Status = "Chờ thẩm định";

        _db.TradeInValuations.Add(model);

        // Tự động ghi nhận Lead tiềm năng (Thu cũ đổi mới)
        _db.CustomerLeads.Add(new CustomerLead
        {
            FullName = model.CustomerName,
            PhoneNumber = model.PhoneNumber,
            Email = model.Email,
            LeadSource = "Thu cũ đổi mới",
            InterestedCarOrService = $"Bán: {model.CurrentBrand} {model.CurrentModel} ({model.ManufactureYear}) -> Đổi: {model.TargetCarModel ?? "Chưa chọn xe mới"}",
            Stage = "Mới tiếp nhận",
            Notes = $"ODO: {model.MileageKm:N0} Km. Tình trạng: {model.ConditionDescription}",
            CreatedAt = DateTime.Now
        });

        _db.SaveChanges();

        await _notify.SendEmailAsync(model.Email ?? user?.Email, $"[AutoGarage] Đã tiếp nhận hồ sơ định giá xe {model.CurrentBrand} {model.CurrentModel}",
            $"<p>Xin chào <strong>{model.CustomerName}</strong>,</p><p>Hồ sơ thẩm định xe <strong>{model.CurrentBrand} {model.CurrentModel} ({model.ManufactureYear})</strong> đã được tiếp nhận.</p>");
        await _notify.SendSmsOrZaloZnsAsync(model.PhoneNumber, "Tiếp nhận định giá xe cũ",
            $"AutoGarage đã tiếp nhận hồ sơ định giá xe {model.CurrentBrand} {model.CurrentModel}. Chuyên viên sẽ phản hồi sớm nhất.");

        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Gửi thông tin thành công!";
        TempData["ToastMsg"] = $"Hồ sơ định giá xe {model.CurrentBrand} {model.CurrentModel} đã được gửi tới chuyên viên thẩm định. Chúng tôi sẽ gửi kết quả định giá sớm nhất!";

        return RedirectToAction("Valuation");
    }

    // ==========================================
    // 8. TRA CỨU LỊCH SỬ BẢO HÀNH / BẢO DƯỠNG
    // ==========================================
    [HttpGet]
    public IActionResult History(string? query)
    {
        List<ServiceHistoryRecord> results = new();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var cleanQuery = query.Trim();
            if (cleanQuery.Length < 3)
            {
                TempData["ToastType"] = "warning";
                TempData["ToastTitle"] = "Từ khóa quá ngắn";
                TempData["ToastMsg"] = "Vui lòng nhập tối thiểu 3 ký tự (Biển số xe, số khung VIN hoặc SĐT) để tra cứu!";
                ViewBag.Query = query;
                return View(results);
            }

            var q = cleanQuery.Replace("-", "").Replace(".", "").Replace(" ", "").ToLower();
            results = _db.ServiceHistoryRecords
                .AsEnumerable()
                .Where(r => 
                    (r.LicensePlate != null && r.LicensePlate.Replace("-", "").Replace(".", "").Replace(" ", "").ToLower().Contains(q)) ||
                    (r.VinNumber != null && r.VinNumber.Trim().ToLower().Contains(q.ToLower())) ||
                    (r.PhoneNumber != null && r.PhoneNumber.Contains(q))
                )
                .OrderByDescending(r => r.ServiceDate)
                .ToList();
        }

        ViewBag.Query = query;
        return View(results);
    }
}
