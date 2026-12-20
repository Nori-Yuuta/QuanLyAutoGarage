namespace AutoGarageMVC.Controllers;

using AutoGarageMVC.Models;
using AutoGarageMVC.Models.ViewModels;
using AutoGarageMVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Authorize]
public class ProfileController : Controller
{
    private readonly AutoGarageDbContext _db;
    private readonly PasswordHasher _hasher;
    private readonly AuthService _auth;

    public ProfileController(AutoGarageDbContext db, PasswordHasher hasher, AuthService auth)
    {
        _db = db;
        _hasher = hasher;
        _auth = auth;
    }

    [HttpGet]
    public IActionResult Index(string? tab = null, int? notifId = null)
    {
        var email = User.Identity?.Name;
        var user = _db.Users.FirstOrDefault(u => u.Email == email);
        if (user == null) return RedirectToAction("Login", "Auth");

        var orders = _db.Orders
            .Include(o => o.Items)
            .Where(o => o.UserId == user.Id || o.UserEmail == email)
            .OrderByDescending(o => o.CreatedAt)
            .ToList();

        var notifications = _db.Notifications
            .Where(n => n.UserId == null || n.UserId == user.Id)
            .OrderByDescending(n => n.Date)
            .ThenByDescending(n => n.Id)
            .ToList();

        var deposits = _db.CarDepositBookings
            .Where(d => d.UserId == user.Id || (!string.IsNullOrEmpty(email) && d.Email == email))
            .OrderByDescending(d => d.CreatedAt)
            .ToList();

        var testDrives = _db.TestDriveBookings
            .Where(t => t.UserId == user.Id || (!string.IsNullOrEmpty(email) && t.Email == email))
            .OrderByDescending(t => t.CreatedAt)
            .ToList();

        var serviceAppointments = _db.ServiceAppointments
            .Where(s => s.UserId == user.Id || (!string.IsNullOrEmpty(user.Phone) && s.PhoneNumber == user.Phone))
            .OrderByDescending(s => s.CreatedAt)
            .ToList();

        var tradeIns = _db.TradeInValuations
            .Where(t => t.UserId == user.Id || (!string.IsNullOrEmpty(email) && t.Email == email) || (!string.IsNullOrEmpty(user.Phone) && t.PhoneNumber == user.Phone))
            .OrderByDescending(t => t.CreatedAt)
            .ToList();

        var rawWishlist = _db.WishlistItems
            .Where(w => w.UserId == user.Id)
            .OrderByDescending(w => w.CreatedAt)
            .ToList();

        var wishlistDisplay = new List<WishlistDisplayVM>();
        foreach (var w in rawWishlist)
        {
            if (w.ItemType == "car")
            {
                var c = _db.Cars.Find(w.ItemId);
                if (c != null)
                {
                    wishlistDisplay.Add(new WishlistDisplayVM
                    {
                        Id = w.Id,
                        ItemType = "car",
                        ItemId = c.Id,
                        Name = c.Name,
                        Subtitle = $"{c.Brand} • {c.Year}",
                        Price = c.Price,
                        ImageUrl = c.ImageUrl
                    });
                }
            }
            else
            {
                var a = _db.Accessories.Find(w.ItemId);
                if (a != null)
                {
                    wishlistDisplay.Add(new WishlistDisplayVM
                    {
                        Id = w.Id,
                        ItemType = "acc",
                        ItemId = a.Id,
                        Name = a.Name,
                        Subtitle = a.Category,
                        Price = a.Price,
                        ImageUrl = a.ImageUrl
                    });
                }
            }
        }

        var vm = new ProfileVM
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            Phone = user.Phone,
            Orders = orders,
            Notifications = notifications,
            Deposits = deposits,
            TestDrives = testDrives,
            ServiceAppointments = serviceAppointments,
            TradeIns = tradeIns,
            Wishlist = wishlistDisplay
        };

        ViewBag.ActiveTab = tab;
        ViewBag.HighlightNotifId = notifId;

        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> UpdateInfo(ProfileVM vm)
    {
        var email = User.Identity?.Name;
        var user = _db.Users.FirstOrDefault(u => u.Email == email);
        if (user == null) return RedirectToAction("Login", "Auth");

        var cleanName = (vm.Name ?? "").Trim();
        var cleanPhone = (vm.Phone ?? "").Trim().Replace(" ", "").Replace(".", "").Replace("-", "");
        if (cleanName.Length < 2 || cleanName.Length > 100 || !System.Text.RegularExpressions.Regex.IsMatch(cleanPhone, @"^0[35789][0-9]{8}$"))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Thông tin không hợp lệ";
            TempData["ToastMsg"] = "Họ tên phải từ 2–100 ký tự và Số điện thoại phải đúng 10 số di động VN (đầu 03, 05, 07, 08, 09)!";
            return RedirectToAction("Index");
        }

        user.Name = cleanName;
        user.Phone = cleanPhone;
        _db.SaveChanges();
        await _auth.SignInAsync(user, true);

        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Thành công!";
        TempData["ToastMsg"] = "Thông tin cá nhân đã được cập nhật.";

        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult ChangePassword(string oldPassword, string newPassword, string confirmPassword)
    {
        var email = User.Identity?.Name;
        var user = _db.Users.FirstOrDefault(u => u.Email == email);
        if (user == null) return RedirectToAction("Login", "Auth");

        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Lỗi!";
            TempData["ToastMsg"] = "Mật khẩu mới phải có ít nhất 6 ký tự.";
            return RedirectToAction("Index");
        }

        if (newPassword != confirmPassword)
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Lỗi!";
            TempData["ToastMsg"] = "Mật khẩu xác nhận không khớp.";
            return RedirectToAction("Index");
        }

        if (!_hasher.Verify(oldPassword, user.PasswordHash))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Lỗi!";
            TempData["ToastMsg"] = "Mật khẩu hiện tại không chính xác.";
            return RedirectToAction("Index");
        }

        user.PasswordHash = _hasher.Hash(newPassword);
        _db.SaveChanges();

        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Thành công!";
        TempData["ToastMsg"] = "Đổi mật khẩu thành công!";

        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult CancelDeposit(int id)
    {
        var email = User.Identity?.Name;
        var user = _db.Users.FirstOrDefault(u => u.Email == email);
        if (user == null) return RedirectToAction("Login", "Auth");

        var deposit = _db.CarDepositBookings.FirstOrDefault(d => d.Id == id && (d.UserId == user.Id || d.Email == email));
        if (deposit == null) return NotFound();

        if (deposit.PaymentStatus == "Chờ thanh toán")
        {
            deposit.PaymentStatus = "Đã hủy";
            if (deposit.CarId.HasValue)
            {
                var car = _db.Cars.Find(deposit.CarId.Value);
                if (car != null)
                {
                    car.Stock += 1;
                    car.Status = car.Stock == 0 ? "Tạm hết hàng" : (car.Stock < 3 ? "Đặt trước" : "Sẵn sàng giao");
                }
            }
            TempData["ToastMsg"] = $"Đã hủy đơn đặt cọc {deposit.DepositCode}.";
        }
        else if (deposit.PaymentStatus == "Đã thanh toán" || deposit.PaymentStatus == "Đã xác nhận giữ xe")
        {
            deposit.PaymentStatus = "Yêu cầu hoàn cọc";
            TempData["ToastMsg"] = $"Đã gửi yêu cầu hoàn cọc cho mã {deposit.DepositCode}. Bộ phận CSKH sẽ liên hệ xử lý trong 24h.";
        }
        else
        {
            TempData["ToastMsg"] = "Đơn đặt cọc này không thể thay đổi trạng thái.";
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Thông báo";
            return RedirectToAction("Index", new { tab = "deposits" });
        }

        _db.SaveChanges();
        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Cập nhật thành công";
        return RedirectToAction("Index", new { tab = "deposits" });
    }

    [HttpPost]
    public IActionResult CancelTestDrive(int id)
    {
        var email = User.Identity?.Name;
        var user = _db.Users.FirstOrDefault(u => u.Email == email);
        if (user == null) return RedirectToAction("Login", "Auth");

        var booking = _db.TestDriveBookings.FirstOrDefault(t => t.Id == id && (t.UserId == user.Id || t.Email == email));
        if (booking == null) return NotFound();

        if (booking.Status != "Hoàn thành" && booking.Status != "Đã hủy")
        {
            booking.Status = "Đã hủy";
            _db.SaveChanges();
            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "Đã hủy lịch hẹn";
            TempData["ToastMsg"] = $"Lịch lái thử xe {booking.CarModelName} đã được hủy.";
        }

        return RedirectToAction("Index", new { tab = "testdrives" });
    }

    [HttpPost]
    public IActionResult CancelOrder(int id)
    {
        var email = User.Identity?.Name;
        var user = _db.Users.FirstOrDefault(u => u.Email == email);
        if (user == null) return RedirectToAction("Login", "Auth");

        var order = _db.Orders.Include(o => o.Items).FirstOrDefault(o => o.Id == id && (o.UserId == user.Id || o.UserEmail == email));
        if (order == null) return NotFound();

        if (order.Status == "Chờ xử lý")
        {
            order.Status = "Đã hủy";
            foreach (var it in order.Items)
            {
                if (it.AccessoryId.HasValue)
                {
                    var acc = _db.Accessories.Find(it.AccessoryId.Value);
                    if (acc != null)
                    {
                        acc.Stock += it.Qty;
                        acc.Status = acc.Stock == 0 ? "Tạm hết hàng" : (acc.Stock < 8 ? "Đặt trước" : "Còn hàng");
                    }
                }
            }
            _db.SaveChanges();
            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "Đã hủy đơn hàng";
            TempData["ToastMsg"] = $"Đơn hàng {order.OrderCode} đã được hủy.";
        }
        else
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Không thể hủy";
            TempData["ToastMsg"] = "Chỉ có thể hủy đơn hàng đang ở trạng thái Chờ xử lý.";
        }

        return RedirectToAction("Index", new { tab = "orders" });
    }

    [HttpPost]
    public IActionResult RespondTradeIn(int id, string decision)
    {
        var email = User.Identity?.Name;
        var user = _db.Users.FirstOrDefault(u => u.Email == email);
        if (user == null) return RedirectToAction("Login", "Auth");

        var ti = _db.TradeInValuations.FirstOrDefault(t => t.Id == id && (t.UserId == user.Id || t.Email == email || t.PhoneNumber == user.Phone));
        if (ti == null) return NotFound();

        if (decision == "Đồng ý bán")
        {
            ti.CustomerDecision = "Đồng ý bán";
            ti.Status = "Đã chốt thu xe";
            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "Đã chốt bán xe cũ!";
            TempData["ToastMsg"] = $"Bạn đã đồng ý bán xe {ti.CurrentBrand} {ti.CurrentModel} với giá {ti.EstimatedPrice?.ToString("N0")} ₫. Giá trị này sẽ tự động bù trừ nếu bạn đặt mua xe mới!";
        }
        else
        {
            ti.CustomerDecision = "Từ chối giá";
            ti.Status = "Khách từ chối giá";
            TempData["ToastType"] = "info";
            TempData["ToastTitle"] = "Đã ghi nhận phản hồi";
            TempData["ToastMsg"] = "Bạn đã từ chối mức giá đề xuất. Cố vấn thu mua sẽ liên hệ thương lượng lại nếu bạn có nhu cầu.";
        }
        _db.SaveChanges();
        return RedirectToAction("Index", new { tab = "tradeins" });
    }

    [HttpPost]
    public IActionResult RemoveWishlist(int id)
    {
        var email = User.Identity?.Name;
        var user = _db.Users.FirstOrDefault(u => u.Email == email);
        if (user == null) return RedirectToAction("Login", "Auth");

        var item = _db.WishlistItems.FirstOrDefault(w => w.Id == id && w.UserId == user.Id);
        if (item != null)
        {
            _db.WishlistItems.Remove(item);
            _db.SaveChanges();
            TempData["ToastType"] = "info";
            TempData["ToastTitle"] = "Đã xóa";
            TempData["ToastMsg"] = "Đã xóa khỏi danh sách yêu thích.";
        }

        return RedirectToAction("Index", new { tab = "wishlist" });
    }
}
