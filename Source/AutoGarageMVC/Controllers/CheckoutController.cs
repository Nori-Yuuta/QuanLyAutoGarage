namespace AutoGarageMVC.Controllers;

using AutoGarageMVC.Models;
using AutoGarageMVC.Models.Entities;
using AutoGarageMVC.Models.ViewModels;
using AutoGarageMVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[Authorize]
public class CheckoutController : Controller
{
    private readonly AutoGarageDbContext _db;
    private readonly CartService _cart;
    private readonly EmailSmsService _notify;

    public CheckoutController(AutoGarageDbContext db, CartService cart, EmailSmsService notify)
    {
        _db = db;
        _cart = cart;
        _notify = notify;
    }

    [HttpGet]
    public IActionResult Index()
    {
        var items = _cart.Get();
        if (!items.Any()) return RedirectToAction("Index", "Cart");

        var userEmail = User.Identity?.Name;
        var user = _db.Users.FirstOrDefault(u => u.Email == userEmail);

        ViewBag.Items = items;
        ViewBag.Subtotal = _cart.Subtotal;
        ViewBag.Shipping = _cart.Shipping;
        ViewBag.Total = _cart.Subtotal + _cart.Shipping;

        return View(new CheckoutVM
        {
            Name = user?.Name ?? "",
            Phone = user?.Phone ?? "",
            Email = user?.Email ?? ""
        });
    }

    [HttpPost]
    public async Task<IActionResult> Index(CheckoutVM vm)
    {
        var items = _cart.Get();
        if (!items.Any()) return RedirectToAction("Index", "Cart");

        if (!ModelState.IsValid)
        {
            ViewBag.Items = items;
            ViewBag.Subtotal = _cart.Subtotal;
            ViewBag.Shipping = _cart.Shipping;
            ViewBag.Total = _cart.Subtotal + _cart.Shipping;
            return View(vm);
        }

        var subtotal = _cart.Subtotal;
        var shipping = _cart.Shipping;
        decimal discount = 0;
        var coupon = vm.Coupon?.Trim().ToUpper();

        if (!string.IsNullOrEmpty(coupon))
        {
            var activeEvent = _db.Events.FirstOrDefault(e =>
                e.Code != null &&
                e.Code.ToUpper() == coupon &&
                (e.Status == "Đang diễn ra" || e.Status == "active") &&
                e.EndDate >= DateTime.Today);

            if (activeEvent != null)
            {
                if (coupon == "SHIPFREE")
                {
                    shipping = 0;
                }
                else
                {
                    var pctMatch = System.Text.RegularExpressions.Regex.Match(activeEvent.Name + " " + coupon, @"(\d{1,2})");
                    decimal pct = pctMatch.Success && decimal.TryParse(pctMatch.Value, out var p) && p > 0 && p <= 50 ? p / 100m : 0.10m;
                    discount = Math.Min(subtotal * pct, 500_000m);
                }
            }
            else if (coupon == "SALE30")
            {
                discount = Math.Min(subtotal * 0.3m, 500_000m);
            }
            else if (coupon == "WELCOME10")
            {
                discount = Math.Min(subtotal * 0.1m, 200_000m);
            }
            else if (coupon == "SHIPFREE")
            {
                shipping = 0;
            }
            else
            {
                ModelState.AddModelError("Coupon", "Mã giảm giá không hợp lệ hoặc đã hết hạn.");
                TempData["ToastType"] = "warning";
                TempData["ToastTitle"] = "Mã giảm giá không hợp lệ";
                TempData["ToastMsg"] = $"Mã '{coupon}' không tồn tại hoặc đã hết hạn sử dụng!";
                ViewBag.Items = items;
                ViewBag.Subtotal = subtotal;
                ViewBag.Shipping = shipping;
                ViewBag.Total = subtotal + shipping;
                return View(vm);
            }
        }

        // Kiểm tra tồn kho trước khi tạo đơn hàng
        foreach (var it in items)
        {
            var acc = _db.Accessories.Find(it.Id);
            if (acc == null || acc.Stock < it.Qty)
            {
                TempData["ToastType"] = "warning";
                TempData["ToastTitle"] = "Không đủ tồn kho";
                TempData["ToastMsg"] = acc == null
                    ? $"Sản phẩm {it.Name} không còn tồn tại."
                    : $"Sản phẩm {acc.Name} chỉ còn {acc.Stock} chiếc trong kho!";
                ViewBag.Items = items;
                ViewBag.Subtotal = subtotal;
                ViewBag.Shipping = shipping;
                ViewBag.Total = Math.Max(0, subtotal + shipping - discount);
                return View(vm);
            }
        }

        var email = User.Identity?.Name;
        var currentUser = !string.IsNullOrEmpty(email) ? _db.Users.FirstOrDefault(u => u.Email == email) : null;

        var order = new Order
        {
            OrderCode = "ORD" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            UserId = currentUser?.Id,
            UserEmail = email ?? vm.Email ?? "guest@autogarage.vn",
            RecipientName = vm.Name,
            RecipientPhone = vm.Phone,
            RecipientEmail = vm.Email,
            Province = vm.Province,
            District = vm.District,
            Address = vm.Address,
            Note = vm.Note,
            Payment = vm.Payment,
            Coupon = coupon,
            Subtotal = subtotal,
            Shipping = shipping,
            Discount = discount,
            Total = Math.Max(0, subtotal + shipping - discount),
            Items = items.Select(i => new OrderItem
            {
                AccessoryId = i.Id,
                Name = i.Name,
                ImageUrl = i.ImageUrl,
                Category = i.Category,
                Price = i.Price,
                Qty = i.Qty
            }).ToList()
        };

        _db.Orders.Add(order);

        // Trừ tồn kho phụ kiện & tự động cập nhật trạng thái (< 8 -> Đặt trước)
        foreach (var it in items)
        {
            var acc = _db.Accessories.Find(it.Id);
            if (acc != null)
            {
                acc.Stock = Math.Max(0, acc.Stock - it.Qty);
                acc.Status = acc.Stock == 0 ? "Tạm hết hàng" : (acc.Stock < 8 ? "Đặt trước" : "Còn hàng");
            }
        }

        // Gửi thông báo đặt hàng cho khách hàng
        if (currentUser != null)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = currentUser.Id,
                Title = $"Đặt hàng thành công {order.OrderCode}",
                Content = $"Đơn hàng {order.OrderCode} trị giá {order.Total:N0} ₫ đã được tiếp nhận và đang chờ xử lý.",
                Date = DateTime.Now
            });
        }

        _db.SaveChanges();
        _cart.Clear();

        await _notify.SendEmailAsync(vm.Email ?? email, $"[AutoGarage] Xác nhận đơn hàng #{order.OrderCode}",
            $"<p>Xin chào <strong>{vm.Name}</strong>,</p><p>Đơn hàng <strong>{order.OrderCode}</strong> trị giá <strong>{order.Total:N0} ₫</strong> đã được tiếp nhận.</p>");
        await _notify.SendSmsOrZaloZnsAsync(vm.Phone, "Đặt hàng thành công AutoGarage",
            $"Đơn hàng {order.OrderCode} trị giá {order.Total:N0} đ đã được tiếp nhận.");

        var payLower = (vm.Payment ?? "cod").Trim().ToLower();
        if (payLower == "vnpay" || payLower == "momo" || payLower == "qr" || payLower == "bank")
        {
            return RedirectToAction("Gateway", "Payment", new { type = "order", code = order.OrderCode });
        }

        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Đặt hàng thành công!";
        TempData["ToastMsg"] = $"Mã đơn: {order.OrderCode} — Tổng: {order.Total:N0} ₫";

        return RedirectToAction("Index", "Profile", new { tab = "orders" });
    }
}
