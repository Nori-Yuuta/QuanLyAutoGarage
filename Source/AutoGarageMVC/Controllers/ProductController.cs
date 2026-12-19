namespace AutoGarageMVC.Controllers;

using AutoGarageMVC.Models;
using AutoGarageMVC.Models.Entities;
using AutoGarageMVC.Services;
using Microsoft.AspNetCore.Mvc;

public class ProductController : Controller
{
    private readonly AutoGarageDbContext _db;
    private readonly CartService _cart;

    public ProductController(AutoGarageDbContext db, CartService cart)
    {
        _db = db;
        _cart = cart;
    }

    public IActionResult Detail(string type, int id)
    {
        if (type == "car")
        {
            var car = _db.Cars.Find(id);
            if (car == null) return NotFound();

            ViewBag.Type = "car";
            ViewBag.Car = car;

            var brandLower = car.Brand.ToLower();
            var firstBrandWord = brandLower.Split(new[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? brandLower;
            var nameWords = car.Name.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            ViewBag.Compat = _db.Accessories
                .ToList()
                .Where(a => !string.IsNullOrWhiteSpace(a.Compat) && (
                    a.Compat.ToLower().Contains(firstBrandWord) ||
                    nameWords.Any(w => w.Length > 2 && a.Compat.ToLower().Contains(w)) ||
                    a.Compat.ToLower().Contains("mọi dòng xe")))
                .ToList();

            LoadReviewAndWishlist("car", id);
            return View("Detail", car);
        }

        if (type == "acc" || type == "accessory")
        {
            var acc = _db.Accessories.Find(id);
            if (acc == null) return NotFound();

            ViewBag.Type = "acc";
            ViewBag.Accessory = acc;

            LoadReviewAndWishlist("acc", id);
            return View("Detail", acc);
        }

        return BadRequest("Loại sản phẩm không hợp lệ. Vui lòng quay lại trang chủ.");
    }

    [HttpPost]
    public IActionResult AddToCart(int id, int qty = 1)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Yêu cầu đăng nhập";
            TempData["ToastMsg"] = "Vui lòng đăng nhập hoặc đăng ký tài khoản để mua hàng!";
            return RedirectToAction("Login", "Auth", new { returnUrl = $"/Product/Detail?type=acc&id={id}" });
        }

        var acc = _db.Accessories.Find(id);
        if (acc == null) return NotFound();

        int reqQty = Math.Max(1, qty);
        var existingQty = _cart.Get().FirstOrDefault(x => x.Id == acc.Id)?.Qty ?? 0;
        if (acc.Stock <= 0 || existingQty + reqQty > acc.Stock)
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Không đủ tồn kho";
            TempData["ToastMsg"] = acc.Stock <= 0
                ? $"Phụ kiện {acc.Name} hiện đã tạm hết hàng."
                : $"Phụ kiện {acc.Name} chỉ còn {acc.Stock} sản phẩm trong kho!";
            return RedirectToAction("Detail", new { type = "acc", id });
        }

        var cleanPrice = System.Text.RegularExpressions.Regex.Replace(acc.Price, @"[^\d]", "");
        decimal price = decimal.TryParse(cleanPrice, out var p) ? p : 0;

        _cart.Add(new CartItem(
            acc.Id,
            acc.Name,
            price,
            acc.ImageUrl,
            acc.Category,
            reqQty
        ));

        TempData["ToastType"] = "cart";
        TempData["ToastTitle"] = "Đã thêm vào giỏ!";
        TempData["ToastMsg"] = $"{Math.Max(1, qty)} × {acc.Name}";

        return RedirectToAction("Index", "Cart");
    }

    private void LoadReviewAndWishlist(string itemType, int itemId)
    {
        var reviews = _db.ProductReviews
            .Where(r => r.ItemType == itemType && r.ItemId == itemId && r.IsApproved)
            .OrderByDescending(r => r.CreatedAt)
            .ToList();
        ViewBag.Reviews = reviews;
        ViewBag.AvgRating = reviews.Any() ? Math.Round(reviews.Average(r => r.Rating), 1) : 0;

        bool inWishlist = false;
        if (User.Identity?.IsAuthenticated == true)
        {
            var email = User.Identity.Name;
            var userId = _db.Users.Where(u => u.Email == email).Select(u => (int?)u.Id).FirstOrDefault();
            if (userId.HasValue)
            {
                inWishlist = _db.WishlistItems.Any(w => w.UserId == userId.Value && w.ItemType == itemType && w.ItemId == itemId);
            }
        }
        ViewBag.InWishlist = inWishlist;
    }

    [HttpPost]
    public IActionResult AddReview(string itemType, int itemId, int rating, string comment, string? reviewerName)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Yêu cầu đăng nhập";
            TempData["ToastMsg"] = "Vui lòng đăng nhập để gửi đánh giá sản phẩm!";
            return RedirectToAction("Login", "Auth", new { returnUrl = $"/Product/Detail?type={itemType}&id={itemId}" });
        }

        if (string.IsNullOrWhiteSpace(comment))
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Thiếu nội dung";
            TempData["ToastMsg"] = "Vui lòng nhập nội dung đánh giá!";
            return RedirectToAction("Detail", new { type = itemType, id = itemId });
        }

        var email = User.Identity.Name;
        var user = _db.Users.FirstOrDefault(u => u.Email == email);
        if (user == null) return RedirectToAction("Login", "Auth");

        var normType = itemType == "acc" ? "acc" : "car";
        var oneMinAgo = DateTime.Now.AddSeconds(-60);
        if (_db.ProductReviews.Any(r => r.UserId == user.Id && r.ItemType == normType && r.ItemId == itemId && r.CreatedAt >= oneMinAgo))
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Thao tác quá nhanh";
            TempData["ToastMsg"] = "Vui lòng chờ 1 phút trước khi gửi thêm đánh giá cho sản phẩm này.";
            return RedirectToAction("Detail", new { type = normType, id = itemId });
        }

        _db.ProductReviews.Add(new ProductReview
        {
            UserId = user.Id,
            ReviewerName = user.Name,
            ItemType = normType,
            ItemId = itemId,
            Rating = Math.Clamp(rating, 1, 5),
            Comment = comment.Trim(),
            IsApproved = true,
            CreatedAt = DateTime.Now
        });
        _db.SaveChanges();

        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Cảm ơn đánh giá của bạn!";
        TempData["ToastMsg"] = "Đánh giá đã được đăng tải.";
        return RedirectToAction("Detail", new { type = itemType, id = itemId });
    }

    [HttpPost]
    public IActionResult ToggleWishlist(string itemType, int itemId)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return RedirectToAction("Login", "Auth", new { returnUrl = $"/Product/Detail?type={itemType}&id={itemId}" });
        }

        var email = User.Identity.Name;
        var user = _db.Users.FirstOrDefault(u => u.Email == email);
        if (user == null) return RedirectToAction("Login", "Auth");

        var normType = itemType == "acc" ? "acc" : "car";
        var existing = _db.WishlistItems.FirstOrDefault(w => w.UserId == user.Id && w.ItemType == normType && w.ItemId == itemId);
        if (existing != null)
        {
            _db.WishlistItems.Remove(existing);
            TempData["ToastType"] = "info";
            TempData["ToastTitle"] = "Đã bỏ yêu thích";
            TempData["ToastMsg"] = "Đã xóa khỏi danh sách yêu thích.";
        }
        else
        {
            _db.WishlistItems.Add(new WishlistItem
            {
                UserId = user.Id,
                ItemType = normType,
                ItemId = itemId,
                CreatedAt = DateTime.Now
            });
            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "Đã lưu yêu thích!";
            TempData["ToastMsg"] = "Bạn có thể xem lại trong mục Hồ sơ tài khoản.";
        }
        _db.SaveChanges();

        return RedirectToAction("Detail", new { type = itemType, id = itemId });
    }
}
