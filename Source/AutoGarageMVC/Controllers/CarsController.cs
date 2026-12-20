namespace AutoGarageMVC.Controllers;

using AutoGarageMVC.Models;
using AutoGarageMVC.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class CarsController : Controller
{
    private readonly AutoGarageDbContext _db;

    public CarsController(AutoGarageDbContext db)
    {
        _db = db;
    }

    // 1. DANH SÁCH XE & BỘ LỌC TÌM KIẾM CHUYÊN SÂU
    public IActionResult Index(
        string? brand,
        string? search,
        string? priceRange,
        string? fuel,
        string? transmission,
        int? seats,
        string? sortBy,
        int page = 1)
    {
        var query = _db.Cars.AsNoTracking().AsQueryable();

        // Lọc Hãng xe
        if (!string.IsNullOrWhiteSpace(brand))
        {
            query = query.Where(c => c.Brand.ToLower() == brand.ToLower() || c.Brand.ToLower().Contains(brand.ToLower()));
        }

        // Tìm kiếm theo từ khóa (Tên xe, Hãng)
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(c => c.Name.ToLower().Contains(s) || c.Brand.ToLower().Contains(s));
        }

        // Lọc Nhiên liệu (Xăng, Dầu, Hybrid, Điện)
        if (!string.IsNullOrWhiteSpace(fuel))
        {
            query = query.Where(c => c.Fuel != null && c.Fuel.ToLower().Contains(fuel.ToLower()));
        }

        // Lọc Hộp số (Tự động, CVT, Số sàn)
        if (!string.IsNullOrWhiteSpace(transmission))
        {
            query = query.Where(c => c.Transmission != null && c.Transmission.ToLower().Contains(transmission.ToLower()));
        }

        // Lọc Số chỗ ngồi
        if (seats.HasValue && seats.Value > 0)
        {
            query = query.Where(c => c.Seats == seats.Value);
        }

        // Lọc Khoảng giá trực tiếp trên SQL Server bằng PriceNumeric
        if (!string.IsNullOrWhiteSpace(priceRange))
        {
            query = priceRange switch
            {
                "under-600" => query.Where(c => c.PriceNumeric < 600_000_000m),
                "600-1000" => query.Where(c => c.PriceNumeric >= 600_000_000m && c.PriceNumeric <= 1_000_000_000m),
                "1000-1500" => query.Where(c => c.PriceNumeric > 1_000_000_000m && c.PriceNumeric <= 1_500_000_000m),
                "above-1500" => query.Where(c => c.PriceNumeric > 1_500_000_000m),
                _ => query
            };
        }

        // Sắp xếp trực tiếp trên SQL Server
        query = sortBy switch
        {
            "price-asc" => query.OrderBy(c => c.PriceNumeric),
            "price-desc" => query.OrderByDescending(c => c.PriceNumeric),
            "year-desc" => query.OrderByDescending(c => c.Year),
            "name-asc" => query.OrderBy(c => c.Name),
            _ => query.OrderByDescending(c => c.Id)
        };

        ViewBag.Brand = brand;
        ViewBag.Search = search;
        ViewBag.PriceRange = priceRange;
        ViewBag.Fuel = fuel;
        ViewBag.Transmission = transmission;
        ViewBag.Seats = seats;
        ViewBag.SortBy = sortBy;
        ViewBag.AllBrands = new[] { "toyota", "honda", "ford", "mazda", "bmw", "mercedes" };

        const int pageSize = 9;
        var totalItems = query.Count();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;

        var items = query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new Car
            {
                Id = c.Id,
                Name = c.Name,
                Brand = c.Brand,
                Price = c.Price,
                PriceNumeric = c.PriceNumeric,
                ImageUrl = c.ImageUrl,
                Year = c.Year,
                Fuel = c.Fuel,
                Transmission = c.Transmission,
                Seats = c.Seats,
                Stock = c.Stock,
                Status = c.Status
            })
            .ToList();

        return View(items);
    }

    // 2. SO SÁNH XE (CAR COMPARISON TOOL)
    public IActionResult Compare(int? car1, int? car2)
    {
        var allCars = _db.Cars.AsNoTracking().OrderBy(c => c.Brand).ThenBy(c => c.Name).ToList();
        ViewBag.AllCars = allCars;

        if (car1.HasValue && car2.HasValue && car1.Value > 0 && car1.Value == car2.Value)
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Trùng mẫu xe so sánh";
            TempData["ToastMsg"] = "Bạn đang chọn cùng 1 mẫu xe. Vui lòng chọn 2 mẫu xe khác nhau để đối chiếu chính xác hơn!";
        }

        // Lấy danh sách các xe được chọn để so sánh (tối đa 2 xe)
        var selectedIds = new List<int>();
        if (car1.HasValue && car1.Value > 0) selectedIds.Add(car1.Value);
        if (car2.HasValue && car2.Value > 0 && car2.Value != car1) selectedIds.Add(car2.Value);

        // Mặc định nếu chưa chọn xe nào, lấy 2 xe đầu tiên để người dùng thấy bảng mẫu
        if (!selectedIds.Any() && allCars.Count >= 2)
        {
            selectedIds.Add(allCars[0].Id);
            selectedIds.Add(allCars[1].Id);
        }

        var comparisonCars = new List<Car>();
        foreach (var id in selectedIds)
        {
            var found = allCars.FirstOrDefault(c => c.Id == id);
            if (found != null) comparisonCars.Add(found);
        }

        ViewBag.Car1 = car1 ?? (comparisonCars.Count > 0 ? comparisonCars[0].Id : 0);
        ViewBag.Car2 = car2 ?? (comparisonCars.Count > 1 ? comparisonCars[1].Id : 0);

        return View(comparisonCars);
    }

    // 3. DỰ TOÁN TRẢ GÓP & CHI PHÍ LĂN BÁNH (CALCULATOR)
    public IActionResult Calculator(int? carId, decimal? customPrice)
    {
        var allCars = _db.Cars.OrderBy(c => c.Brand).ThenBy(c => c.Name).ToList();
        ViewBag.AllCars = allCars;
        ViewBag.SelectedCarId = carId ?? (allCars.FirstOrDefault()?.Id ?? 0);
        ViewBag.CustomPrice = customPrice;
        return View();
    }

    // 3B. CẤU HÌNH XE & BÁO GIÁ (BUILD & PRICE - CHUẨN FORD.COM.VN)
    [HttpGet]
    public IActionResult Configure(int? carId)
    {
        var allCars = _db.Cars.OrderBy(c => c.Brand).ThenBy(c => c.Name).ToList();
        var selectedCar = carId.HasValue
            ? allCars.FirstOrDefault(c => c.Id == carId.Value) ?? allCars.FirstOrDefault()
            : allCars.FirstOrDefault();

        ViewBag.AllCars = allCars;
        ViewBag.SelectedCar = selectedCar;
        ViewBag.SelectedCarBasePrice = ParsePriceToNumber(selectedCar?.Price);

        var brandLower = selectedCar?.Brand.ToLower() ?? "";
        var firstBrandWord = brandLower.Split(new[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? brandLower;
        var nameWords = (selectedCar?.Name ?? "").ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var allAccessories = _db.Accessories.ToList();
        var accessories = allAccessories
            .Where(a => !string.IsNullOrWhiteSpace(a.Compat) && (
                a.Compat.ToLower().Contains(firstBrandWord) ||
                nameWords.Any(w => w.Length > 2 && a.Compat.ToLower().Contains(w)) ||
                a.Compat.ToLower().Contains("mọi dòng xe")))
            .Take(8)
            .ToList();
        if (!accessories.Any())
        {
            accessories = allAccessories.Take(6).ToList();
        }
        ViewBag.Accessories = accessories;

        var userEmail = User.Identity?.Name;
        var user = !string.IsNullOrEmpty(userEmail) ? _db.Users.FirstOrDefault(u => u.Email == userEmail) : null;
        ViewBag.CustomerUser = user;

        return View();
    }

    [HttpPost]
    public IActionResult RequestQuote(
        int carId,
        string versionName,
        string exteriorColor,
        string interiorColor,
        string? accessoriesSummary,
        string dealerName,
        decimal estimatedTotal,
        string customerName,
        string phoneNumber,
        string? email,
        string? note)
    {
        if (string.IsNullOrWhiteSpace(customerName) || string.IsNullOrWhiteSpace(phoneNumber))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Thiếu thông tin";
            TempData["ToastMsg"] = "Vui lòng nhập Họ tên và Số điện thoại để nhận báo giá!";
            return RedirectToAction("Configure", new { carId });
        }

        var phoneClean = phoneNumber.Trim().Replace(" ", "").Replace(".", "").Replace("-", "");
        if (!System.Text.RegularExpressions.Regex.IsMatch(phoneClean, @"^0[35789][0-9]{8}$"))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Số điện thoại không hợp lệ";
            TempData["ToastMsg"] = "Vui lòng nhập số điện thoại di động hợp lệ (10 số, bắt đầu bằng 03, 05, 07, 08, 09)!";
            return RedirectToAction("Configure", new { carId });
        }

        var car = _db.Cars.Find(carId);
        var carLabel = car != null ? $"{car.Name} ({car.Brand})" : "Mẫu xe AutoGarage";
        var accInfo = string.IsNullOrWhiteSpace(accessoriesSummary) ? "Không chọn thêm" : accessoriesSummary;
        var dealerInfo = string.IsNullOrWhiteSpace(dealerName) ? "Showroom Trung Tâm Q.1" : dealerName;

        _db.CustomerLeads.Add(new CustomerLead
        {
            FullName = customerName.Trim(),
            PhoneNumber = phoneClean,
            Email = email?.Trim(),
            LeadSource = "Báo giá cấu hình xe",
            InterestedCarOrService = $"{carLabel} | {versionName} | {exteriorColor}",
            Stage = "Mới tiếp nhận",
            ExpectedValue = estimatedTotal > 0 ? estimatedTotal : ParsePriceToNumber(car?.Price),
            Notes = $"Đại lý: {dealerInfo}. Nội thất: {interiorColor}. Phụ kiện: {accInfo}. Ghi chú: {note}",
            CreatedAt = DateTime.Now
        });
        _db.SaveChanges();

        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Đã gửi yêu cầu báo giá!";
        TempData["ToastMsg"] = $"Đại lý {dealerInfo} đã nhận cấu hình xe {carLabel} và sẽ gửi báo giá lăn bánh + ưu đãi qua SĐT {phoneClean}.";

        return RedirectToAction("Configure", new { carId });
    }

    // 4. ĐĂNG KÝ LÁI THỬ TRỰC TUYẾN (BOOK A TEST DRIVE)
    public IActionResult TestDrive(int? carId, string? dealer)
    {
        var allCars = _db.Cars.OrderBy(c => c.Brand).ThenBy(c => c.Name).ToList();
        ViewBag.AllCars = allCars;
        ViewBag.SelectedCarId = carId;
        ViewBag.SelectedDealer = dealer;

        // Tự động điền thông tin nếu khách hàng đã đăng nhập
        var userEmail = User.Identity?.Name;
        var user = !string.IsNullOrEmpty(userEmail) ? _db.Users.FirstOrDefault(u => u.Email == userEmail) : null;
        ViewBag.CustomerUser = user;

        return View();
    }

    [HttpPost]
    public IActionResult BookTestDrive(TestDriveBooking booking, string? dealerName)
    {
        if (string.IsNullOrWhiteSpace(booking.CustomerName) || string.IsNullOrWhiteSpace(booking.PhoneNumber))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Thiếu thông tin";
            TempData["ToastMsg"] = "Vui lòng nhập đầy đủ Họ tên và Số điện thoại liên hệ!";
            return RedirectToAction("TestDrive", new { carId = booking.CarId });
        }

        // Kiểm tra định dạng số điện thoại Việt Nam
        var phoneClean = booking.PhoneNumber.Trim().Replace(" ", "").Replace(".", "").Replace("-", "");
        if (!System.Text.RegularExpressions.Regex.IsMatch(phoneClean, @"^0[35789][0-9]{8}$"))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Số điện thoại không hợp lệ";
            TempData["ToastMsg"] = "Vui lòng nhập số điện thoại di động hợp lệ (10 số, bắt đầu bằng 03, 05, 07, 08, 09)!";
            return RedirectToAction("TestDrive", new { carId = booking.CarId });
        }
        booking.PhoneNumber = phoneClean;

        // Kiểm tra ngày hẹn lái thử phải từ ngày hôm nay trở đi
        if (booking.PreferredDate.Date < DateTime.Today)
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Ngày hẹn không hợp lệ";
            TempData["ToastMsg"] = "Ngày hẹn lái thử phải từ ngày hôm nay trở đi!";
            return RedirectToAction("TestDrive", new { carId = booking.CarId });
        }

        // Chống đặt trùng lịch lái thử (cùng SĐT, xe, ngày và khung giờ)
        bool isDuplicate = _db.TestDriveBookings.Any(t =>
            t.PhoneNumber == phoneClean &&
            t.CarId == booking.CarId &&
            t.PreferredDate.Date == booking.PreferredDate.Date &&
            t.PreferredTimeSlot == booking.PreferredTimeSlot &&
            t.Status != "Đã hủy");
        if (isDuplicate)
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Lịch hẹn bị trùng";
            TempData["ToastMsg"] = $"Số điện thoại {phoneClean} đã đăng ký lái thử mẫu xe này vào ngày {booking.PreferredDate:dd/MM/yyyy} ({booking.PreferredTimeSlot})!";
            return RedirectToAction("TestDrive", new { carId = booking.CarId });
        }

        var userEmail = User.Identity?.Name;
        var user = !string.IsNullOrEmpty(userEmail) ? _db.Users.FirstOrDefault(u => u.Email == userEmail) : null;

        var car = booking.CarId.HasValue ? _db.Cars.Find(booking.CarId.Value) : null;

        booking.UserId = user?.Id;
        booking.CarModelName = car != null ? $"{car.Name} ({car.Brand})" : (string.IsNullOrWhiteSpace(booking.CarModelName) ? "Mẫu xe tư vấn" : booking.CarModelName);
        if (!string.IsNullOrWhiteSpace(dealerName))
        {
            booking.Note = string.IsNullOrWhiteSpace(booking.Note)
                ? $"[Đại lý: {dealerName}]"
                : $"[Đại lý: {dealerName}] {booking.Note}";
        }
        booking.CreatedAt = DateTime.Now;
        booking.Status = "Chờ xác nhận";

        _db.TestDriveBookings.Add(booking);
        _db.SaveChanges();

        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Đăng ký thành công!";
        TempData["ToastMsg"] = $"Cảm ơn quý khách {booking.CustomerName}. AutoGarage đã tiếp nhận yêu cầu lái thử xe {booking.CarModelName} vào ngày {booking.PreferredDate:dd/MM/yyyy}. Chuyên viên tư vấn sẽ liên hệ lại sớm nhất!";

        return RedirectToAction("Index");
    }

    // Tiện ích chuyển chuỗi giá tiền sang số nguyên decimal
    private static decimal ParsePriceToNumber(string? priceStr)
    {
        if (string.IsNullOrWhiteSpace(priceStr)) return 0;
        var digits = new string(priceStr.Where(char.IsDigit).ToArray());
        return decimal.TryParse(digits, out var val) ? val : 0;
    }
}
