namespace AutoGarageMVC.Controllers;

using AutoGarageMVC.Models;
using AutoGarageMVC.Models.Entities;
using AutoGarageMVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Authorize(Roles = "admin")]
public class AdminController : Controller
{
    private readonly AutoGarageDbContext _db;
    private readonly ImageUploadService _img;
    private readonly ExcelImportService _excel;
    private readonly PasswordHasher _hasher;
    private readonly EmailSmsService _notify;
    private readonly AuthService _auth;

    public AdminController(
        AutoGarageDbContext db,
        ImageUploadService img,
        ExcelImportService excel,
        PasswordHasher hasher,
        EmailSmsService notify,
        AuthService auth)
    {
        _db = db;
        _img = img;
        _excel = excel;
        _hasher = hasher;
        _notify = notify;
        _auth = auth;
    }

    private static decimal ParsePriceNumeric(string? priceStr)
    {
        if (string.IsNullOrWhiteSpace(priceStr)) return 0;
        var digits = new string(priceStr.Where(char.IsDigit).ToArray());
        return decimal.TryParse(digits, out var val) ? val : 0;
    }

    private static string SanitizeExcelCell(string? val)
    {
        if (string.IsNullOrEmpty(val)) return "";
        var trimmed = val.TrimStart();
        if (trimmed.Length > 0 && (trimmed[0] == '=' || trimmed[0] == '+' || trimmed[0] == '-' || trimmed[0] == '@' || trimmed[0] == '\t' || trimmed[0] == '\r'))
            return "'" + val;
        return val;
    }

    private static string SanitizeHtmlContent(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return "";
        var s = System.Text.RegularExpressions.Regex.Replace(html, @"<\s*(script|iframe|object|embed|form)\b[^>]*>.*?<\s*/\s*\1\s*>", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
        s = System.Text.RegularExpressions.Regex.Replace(s, @"\bon\w+\s*=\s*(['""]).*?\1", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
        s = System.Text.RegularExpressions.Regex.Replace(s, @"javascript\s*:", "blocked:", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return s;
    }

    // 1. DASHBOARD
    public IActionResult Dashboard(DateTime? fromDate = null, DateTime? toDate = null)
    {
        var endDay = (toDate ?? DateTime.Today).Date;
        var startDay = (fromDate ?? endDay.AddDays(-6)).Date;
        if (startDay > endDay) (startDay, endDay) = (endDay, startDay);
        if ((endDay - startDay).TotalDays > 60) startDay = endDay.AddDays(-60);

        ViewBag.FromDate = startDay.ToString("yyyy-MM-dd");
        ViewBag.ToDate = endDay.ToString("yyyy-MM-dd");

        ViewBag.Revenue = _db.Orders.Where(o => o.Status != "Đã hủy").Sum(o => (decimal?)o.Total) ?? 0;
        ViewBag.OrderCount = _db.Orders.Count();
        ViewBag.PendingOrderCount = _db.Orders.Count(o => o.Status == "Chờ xử lý");
        ViewBag.CarCount = _db.Cars.Count();
        ViewBag.AccCount = _db.Accessories.Count();
        ViewBag.DepositCount = _db.CarDepositBookings.Count();
        ViewBag.DepositTotal = _db.CarDepositBookings.Where(d => d.PaymentStatus != "Đã hủy" && d.PaymentStatus != "Đã hoàn cọc").Sum(d => (decimal?)d.DepositAmount) ?? 0;
        ViewBag.LeadCount = _db.CustomerLeads.Count();
        ViewBag.RecentOrders = _db.Orders.OrderByDescending(o => o.CreatedAt).Take(8).ToList();

        var endExclusive = endDay.AddDays(1);
        var recentOrdersAll = _db.Orders.Where(o => o.CreatedAt >= startDay && o.CreatedAt < endExclusive && o.Status != "Đã hủy").ToList();
        var recentDepositsAll = _db.CarDepositBookings.Where(d => d.CreatedAt >= startDay && d.CreatedAt < endExclusive && d.PaymentStatus != "Đã hủy" && d.PaymentStatus != "Đã hoàn cọc").ToList();

        var labels = new List<string>();
        var orderRevSeries = new List<decimal>();
        var depositRevSeries = new List<decimal>();
        for (var day = startDay; day <= endDay; day = day.AddDays(1))
        {
            labels.Add(day.ToString("dd/MM"));
            orderRevSeries.Add(recentOrdersAll.Where(o => o.CreatedAt.Date == day).Sum(o => o.Total));
            depositRevSeries.Add(recentDepositsAll.Where(d => d.CreatedAt.Date == day).Sum(d => d.DepositAmount));
        }

        var leadGroups = _db.CustomerLeads
            .GroupBy(l => l.Stage)
            .Select(g => new { Stage = g.Key, Count = g.Count() })
            .ToList();

        ViewBag.ChartLabels = labels;
        ViewBag.ChartOrderRevenue = orderRevSeries;
        ViewBag.ChartDepositRevenue = depositRevSeries;
        ViewBag.LeadStageLabels = leadGroups.Select(g => g.Stage).ToList();
        ViewBag.LeadStageCounts = leadGroups.Select(g => g.Count).ToList();

        return View();
    }

    // 2. CARS
    public IActionResult Cars()
    {
        var cars = _db.Cars
            .AsNoTracking()
            .OrderByDescending(c => c.Id)
            .Select(c => new Car
            {
                Id = c.Id,
                Name = c.Name,
                Brand = c.Brand,
                Price = c.Price,
                ImageUrl = c.ImageUrl,
                Year = c.Year,
                Engine = c.Engine,
                Stock = c.Stock,
                Status = c.Status
            })
            .ToList();
        return View(cars);
    }

    [HttpGet]
    public IActionResult GetCarJson(int id)
    {
        var c = _db.Cars.AsNoTracking().FirstOrDefault(x => x.Id == id);
        if (c == null) return NotFound();
        return Json(new
        {
            c.Id,
            c.Name,
            c.Brand,
            c.Price,
            c.Year,
            c.Engine,
            c.Fuel,
            c.Seats,
            c.Transmission,
            c.Origin,
            c.Power,
            c.Torque,
            c.Drivetrain,
            c.Dimensions,
            c.Wheelbase,
            c.GroundClearance,
            c.FuelConsumption,
            c.SafetyFeatures,
            c.Stock,
            c.Status,
            c.VinPrefix,
            c.ImageUrl,
            c.Description
        });
    }

    private static string BuildCarInventoryKey(string? brand, string? name)
    {
        var b = string.Join(" ", (brand ?? "").Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        var n = string.Join(" ", (name ?? "").Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return $"{b}||{n}";
    }

    private (List<Car> NewCars, List<Car> DuplicateCars) SplitNewAndDuplicateCars(List<Car> parsedCars)
    {
        var existingKeys = _db.Cars
            .AsNoTracking()
            .Select(c => new { c.Brand, c.Name })
            .ToList()
            .Select(c => BuildCarInventoryKey(c.Brand, c.Name))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var seenKeys = new HashSet<string>(existingKeys, StringComparer.OrdinalIgnoreCase);
        var newCars = new List<Car>();
        var duplicateCars = new List<Car>();

        foreach (var car in parsedCars)
        {
            var key = BuildCarInventoryKey(car.Brand, car.Name);
            if (seenKeys.Contains(key))
            {
                duplicateCars.Add(car);
            }
            else
            {
                seenKeys.Add(key);
                newCars.Add(car);
            }
        }

        return (newCars, duplicateCars);
    }

    [HttpPost]
    public async Task<IActionResult> SaveCar(Car model, IFormFile? imageFile, IFormFile? excelFile)
    {
        if (excelFile is { Length: > 0 })
        {
            var parsedCars = _excel.ParseCarsSmart(excelFile.OpenReadStream(), excelFile.FileName);
            if (!parsedCars.Any())
            {
                TempData["ToastType"] = "error";
                TempData["ToastTitle"] = "File Excel không hợp lệ";
                TempData["ToastMsg"] = "Không thể đọc dữ liệu từ file. Vui lòng kiểm tra định dạng .xlsx hoặc .csv (UTF-8)!";
                return RedirectToAction("Cars");
            }

            var (cars, duplicates) = SplitNewAndDuplicateCars(parsedCars);
            if (!cars.Any())
            {
                TempData["ToastType"] = "warning";
                TempData["ToastTitle"] = "Tất cả xe đã tồn tại trong kho";
                TempData["ToastMsg"] = $"Đã loại trừ {duplicates.Count} xe vì đã có sẵn trong kho trước đó. Không có xe mới nào được thêm.";
                return RedirectToAction("Cars");
            }

            _db.Cars.AddRange(cars);
            _db.SaveChanges();

            int createdVins = AutoCreateVehicleUnitsForCars(cars);

            var dupNote = duplicates.Any() ? $" (đã loại trừ {duplicates.Count} xe trùng kho)" : "";
            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "AI nhập Excel thành công";
            TempData["ToastMsg"] = createdVins > 0
                ? $"AI đã nhập {cars.Count} mẫu xe mới và thêm {createdVins} số VIN vào Kho Xe Theo VIN{dupNote}."
                : $"AI đã phân tích và nhập {cars.Count} xe mới từ file Excel{dupNote}.";
            return RedirectToAction("Cars");
        }

        // Validate thông tin xe
        if (string.IsNullOrWhiteSpace(model.Name) || string.IsNullOrWhiteSpace(model.Brand))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Thiếu thông tin";
            TempData["ToastMsg"] = "Tên xe và Hãng sản xuất không được để trống!";
            return RedirectToAction("Cars");
        }

        var curYear = DateTime.Now.Year;
        if (model.Year < 1980 || model.Year > curYear + 1)
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Năm sản xuất không hợp lệ";
            TempData["ToastMsg"] = $"Năm sản xuất xe phải từ 1980 đến {curYear + 1}!";
            return RedirectToAction("Cars");
        }

        if (model.Seats <= 0 || model.Seats > 60)
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Số chỗ ngồi không hợp lệ";
            TempData["ToastMsg"] = "Số chỗ ngồi phải từ 1 đến 60 chỗ!";
            return RedirectToAction("Cars");
        }

        if (imageFile is { Length: > 0 })
        {
            var path = await _img.SaveAsync(imageFile);
            if (path == null)
            {
                TempData["ToastType"] = "error";
                TempData["ToastTitle"] = "File ảnh không hợp lệ";
                TempData["ToastMsg"] = "Chỉ chấp nhận ảnh JPG, PNG, WEBP, GIF dung lượng tối đa 10MB!";
                return RedirectToAction("Cars");
            }
            model.ImageUrl = path;
        }

        model.PriceNumeric = ParsePriceNumeric(model.Price);

        if (model.Id == 0)
        {
            _db.Cars.Add(model);
            TempData["ToastMsg"] = "Thêm xe mới thành công!";
        }
        else
        {
            var existing = _db.Cars.Find(model.Id);
            if (existing != null)
            {
                existing.Name = model.Name;
                existing.Brand = model.Brand;
                existing.Price = model.Price;
                existing.PriceNumeric = model.PriceNumeric;
                if (!string.IsNullOrEmpty(model.ImageUrl)) existing.ImageUrl = model.ImageUrl;
                existing.Year = model.Year;
                existing.Engine = model.Engine;
                existing.Fuel = model.Fuel;
                existing.Seats = model.Seats;
                existing.Transmission = model.Transmission;
                existing.Origin = model.Origin;
                existing.Power = model.Power;
                existing.Torque = model.Torque;
                existing.Drivetrain = model.Drivetrain;
                existing.Dimensions = model.Dimensions;
                existing.Wheelbase = model.Wheelbase;
                existing.GroundClearance = model.GroundClearance;
                existing.FuelConsumption = model.FuelConsumption;
                existing.SafetyFeatures = model.SafetyFeatures;
                existing.Description = model.Description;
                existing.Stock = Math.Max(0, model.Stock);
                existing.Status = string.IsNullOrWhiteSpace(model.Status)
                    ? (existing.Stock > 0 ? "Sẵn sàng giao" : "Tạm hết hàng")
                    : model.Status;
                existing.VinPrefix = model.VinPrefix;
            }
            TempData["ToastMsg"] = "Cập nhật thông tin xe thành công!";
        }

        _db.SaveChanges();
        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Thành công!";
        return RedirectToAction("Cars");
    }

    private int AutoCreateVehicleUnitsForCars(IEnumerable<Car> cars)
    {
        var defaultDealerId = _db.Dealers
            .AsNoTracking()
            .Where(d => d.IsActive)
            .OrderBy(d => d.Id)
            .Select(d => (int?)d.Id)
            .FirstOrDefault();

        var existingVins = _db.VehicleUnits
            .AsNoTracking()
            .Select(v => v.VinNumber)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var colors = new[] { "Trắng Ngọc Trai", "Đen Ánh Kim", "Xám Bạc Kim Loại", "Đỏ Pha Lê", "Xanh Đậm" };
        const string alphabet = "ABCDEFGHJKLMNPRSTUVWXYZ0123456789";
        var rng = Random.Shared;
        var newUnits = new List<VehicleUnit>();
        var now = DateTime.Now;
        bool updatedPrefix = false;

        foreach (var car in cars)
        {
            var rawVinField = (car.VinPrefix ?? "").Trim();
            var excelVinTokens = rawVinField
                .Split(new[] { ',', ';', '\n', '\r', '|' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(t => t.Trim().ToUpperInvariant())
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Distinct()
                .ToList();

            // Trường hợp 1: File Excel chứa trực tiếp danh sách số VIN cụ thể (mỗi mã >= 10 ký tự hoặc nhiều mã cách nhau dấu phẩy/chấm phẩy)
            var explicitVins = excelVinTokens
                .Where(t => t.Length >= 10 || excelVinTokens.Count > 1)
                .ToList();

            if (explicitVins.Any())
            {
                int idx = 1;
                foreach (var vin in explicitVins)
                {
                    if (existingVins.Contains(vin)) continue;
                    existingVins.Add(vin);

                    var shortPrefix = new string(vin.Where(char.IsLetterOrDigit).Take(4).ToArray()).ToUpperInvariant();
                    if (shortPrefix.Length < 4) shortPrefix = (shortPrefix + "AGVN").Substring(0, 4);

                    newUnits.Add(new VehicleUnit
                    {
                        CarId = car.Id,
                        DealerId = defaultDealerId,
                        VinNumber = vin,
                        EngineNumber = $"ENG-{shortPrefix}-{car.Id % 100:D2}{idx:D3}",
                        ExteriorColor = colors[(idx - 1) % colors.Length],
                        InteriorColor = "Đen Da Cao Cấp",
                        Status = "Sẵn sàng giao",
                        Note = $"Nhập số VIN từ file Excel ({car.Name})",
                        ArrivalDate = now,
                        CreatedAt = now
                    });
                    idx++;
                }

                // Lưu prefix 4-10 ký tự đầu để gọn gàng trong bảng Cars
                if (rawVinField.Length > 20)
                {
                    car.VinPrefix = new string(explicitVins[0].Take(6).ToArray());
                    updatedPrefix = true;
                }
                continue;
            }

            // Trường hợp 2: Cột VIN là mã lô ngắn (VD: RL0F) hoặc để trống -> tự sinh theo số lượng tồn kho
            if (car.Stock <= 0) continue;
            var unitCount = Math.Min(car.Stock, 50);

            var rawPrefix = !string.IsNullOrWhiteSpace(rawVinField) ? rawVinField : car.Brand;
            var cleanPrefix = new string((rawPrefix ?? "").Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
            if (cleanPrefix.Length < 4) cleanPrefix = (cleanPrefix + "AGVN").Substring(0, 4);
            var prefix4 = cleanPrefix.Substring(0, 4);

            if (string.IsNullOrWhiteSpace(car.VinPrefix))
            {
                car.VinPrefix = prefix4;
                updatedPrefix = true;
            }

            var yearCode = (car.Year > 0 ? car.Year : now.Year) % 100;
            var basePart = $"{prefix4}{yearCode:D2}{car.Id % 1000:D3}";

            for (int i = 1; i <= unitCount; i++)
            {
                string vin;
                int attempt = 0;
                do
                {
                    var suffixChars = new char[4];
                    for (int k = 0; k < 4; k++)
                        suffixChars[k] = alphabet[rng.Next(alphabet.Length)];
                    var seq = (i + attempt) % 10000;
                    vin = $"{basePart}{seq:D4}{new string(suffixChars)}";
                    attempt++;
                } while (existingVins.Contains(vin));

                existingVins.Add(vin);
                newUnits.Add(new VehicleUnit
                {
                    CarId = car.Id,
                    DealerId = defaultDealerId,
                    VinNumber = vin,
                    EngineNumber = $"ENG-{prefix4}-{car.Id % 100:D2}{i:D3}",
                    ExteriorColor = colors[(i - 1) % colors.Length],
                    InteriorColor = "Đen Da Cao Cấp",
                    Status = "Sẵn sàng giao",
                    Note = $"Tự động tạo từ mã lô VIN {prefix4} ({car.Name})",
                    ArrivalDate = now,
                    CreatedAt = now
                });
            }
        }

        if (newUnits.Any())
        {
            _db.VehicleUnits.AddRange(newUnits);
            _db.SaveChanges();
        }
        else if (updatedPrefix)
        {
            _db.SaveChanges();
        }

        return newUnits.Count;
    }

    [HttpPost]
    public IActionResult DeleteCar(int id)
    {
        var c = _db.Cars.Find(id);
        if (c != null)
        {
            bool hasUnits = _db.VehicleUnits.Any(v => v.CarId == id);
            bool hasActiveDeposit = _db.CarDepositBookings.Any(d => d.CarId == id && d.PaymentStatus != "Đã hủy" && d.PaymentStatus != "Đã hoàn cọc");
            if (hasUnits || hasActiveDeposit)
            {
                TempData["ToastType"] = "warning";
                TempData["ToastTitle"] = "Không thể xóa xe";
                TempData["ToastMsg"] = $"Xe {c.Name} đang có xe vật lý (VIN) trong kho hoặc đơn đặt cọc đang mở!";
                return RedirectToAction("Cars");
            }
            _db.Cars.Remove(c);
            _db.SaveChanges();
            TempData["ToastType"] = "info";
            TempData["ToastTitle"] = "Đã xóa";
            TempData["ToastMsg"] = $"Đã xóa xe {c.Name}";
        }
        return RedirectToAction("Cars");
    }

    // 3. ACCESSORIES
    public IActionResult Accessories()
    {
        var accs = _db.Accessories.OrderByDescending(a => a.Id).ToList();
        return View(accs);
    }

    [HttpPost]
    public async Task<IActionResult> SaveAccessory(Accessory model, IFormFile? imageFile, IFormFile? excelFile)
    {
        if (excelFile is { Length: > 0 })
        {
            var accs = _excel.ParseAccessoriesSmart(excelFile.OpenReadStream(), excelFile.FileName);
            if (!accs.Any())
            {
                TempData["ToastType"] = "error";
                TempData["ToastTitle"] = "File Excel không hợp lệ";
                TempData["ToastMsg"] = "Không thể đọc dữ liệu phụ kiện từ file .xlsx hoặc .csv!";
                return RedirectToAction("Accessories");
            }
            _db.Accessories.AddRange(accs);
            _db.SaveChanges();
            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "AI nhập Excel thành công";
            TempData["ToastMsg"] = $"AI đã phân tích và nhập {accs.Count} phụ kiện từ Excel.";
            return RedirectToAction("Accessories");
        }

        // Validate phụ kiện
        if (string.IsNullOrWhiteSpace(model.Name))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Thiếu thông tin";
            TempData["ToastMsg"] = "Tên phụ kiện không được để trống!";
            return RedirectToAction("Accessories");
        }

        if (imageFile is { Length: > 0 })
        {
            var path = await _img.SaveAsync(imageFile);
            if (path == null)
            {
                TempData["ToastType"] = "error";
                TempData["ToastTitle"] = "File ảnh không hợp lệ";
                TempData["ToastMsg"] = "Chỉ chấp nhận ảnh JPG, PNG, WEBP, GIF dung lượng tối đa 10MB!";
                return RedirectToAction("Accessories");
            }
            model.ImageUrl = path;
        }

        if (model.Id == 0)
        {
            model.Stock = Math.Max(0, model.Stock);
            if (string.IsNullOrWhiteSpace(model.Status))
                model.Status = model.Stock == 0 ? "Tạm hết hàng" : (model.Stock < 8 ? "Đặt trước" : "Còn hàng");
            _db.Accessories.Add(model);
            TempData["ToastMsg"] = "Thêm phụ kiện mới thành công!";
        }
        else
        {
            var existing = _db.Accessories.Find(model.Id);
            if (existing != null)
            {
                existing.Name = model.Name;
                existing.Category = model.Category;
                existing.Price = model.Price;
                if (!string.IsNullOrEmpty(model.ImageUrl)) existing.ImageUrl = model.ImageUrl;
                existing.Description = model.Description;
                existing.Material = model.Material;
                existing.Warranty = model.Warranty;
                existing.Compat = model.Compat;
                existing.Brand = model.Brand;
                existing.Origin = model.Origin;
                existing.Dimensions = model.Dimensions;
                existing.PowerOrCapacity = model.PowerOrCapacity;
                existing.Installation = model.Installation;
                existing.Features = model.Features;
                existing.Stock = Math.Max(0, model.Stock);
                existing.Status = string.IsNullOrWhiteSpace(model.Status)
                    ? (existing.Stock == 0 ? "Tạm hết hàng" : (existing.Stock < 8 ? "Đặt trước" : "Còn hàng"))
                    : model.Status;
            }
            TempData["ToastMsg"] = "Cập nhật phụ kiện thành công!";
        }

        _db.SaveChanges();
        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Thành công!";
        return RedirectToAction("Accessories");
    }

    [HttpPost]
    public IActionResult DeleteAccessory(int id)
    {
        var a = _db.Accessories.Find(id);
        if (a != null)
        {
            _db.Accessories.Remove(a);
            _db.SaveChanges();
            TempData["ToastType"] = "info";
            TempData["ToastTitle"] = "Đã xóa";
            TempData["ToastMsg"] = $"Đã xóa phụ kiện {a.Name}";
        }
        return RedirectToAction("Accessories");
    }

    // 4. NOTIFICATIONS
    public IActionResult Notifications()
    {
        var list = _db.Notifications
            .Include(n => n.User)
            .OrderByDescending(n => n.Date)
            .ThenByDescending(n => n.Id)
            .ToList();

        ViewBag.Customers = _db.Users
            .Where(u => u.Role != "admin")
            .OrderBy(u => u.Name)
            .ToList();

        return View(list);
    }

    [HttpPost]
    public IActionResult SaveNotification(Notification model)
    {
        if (model.UserId == 0) model.UserId = null;

        if (model.Id == 0)
        {
            model.Date = DateTime.Now;
            _db.Notifications.Add(model);
            TempData["ToastMsg"] = "Thêm thông báo mới thành công!";
        }
        else
        {
            var existing = _db.Notifications.Find(model.Id);
            if (existing != null)
            {
                existing.Title = model.Title;
                existing.Content = model.Content;
                existing.UserId = model.UserId;
            }
            TempData["ToastMsg"] = "Cập nhật thông báo thành công!";
        }

        _db.SaveChanges();
        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Thành công!";
        return RedirectToAction("Notifications");
    }

    [HttpPost]
    public IActionResult SendDirectNotification(int? targetUserId, string title, string content)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(content))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Thiếu thông tin";
            TempData["ToastMsg"] = "Vui lòng nhập đầy đủ tiêu đề và nội dung thông báo.";
            return RedirectToAction("Notifications", new { tab = "send" });
        }

        int? userId = (targetUserId.HasValue && targetUserId.Value > 0) ? targetUserId.Value : null;

        _db.Notifications.Add(new Notification
        {
            UserId = userId,
            Title = title.Trim(),
            Content = content.Trim(),
            Date = DateTime.Now
        });
        _db.SaveChanges();

        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Đã gửi thông báo!";
        TempData["ToastMsg"] = userId.HasValue
            ? "Thông báo đã được gửi trực tiếp tới khách hàng."
            : "Thông báo đã được gửi tới tất cả khách hàng.";
        return RedirectToAction("Notifications");
    }

    [HttpPost]
    public IActionResult DeleteNotification(int id)
    {
        var n = _db.Notifications.Find(id);
        if (n != null)
        {
            _db.Notifications.Remove(n);
            _db.SaveChanges();
            TempData["ToastType"] = "info";
            TempData["ToastTitle"] = "Đã xóa";
            TempData["ToastMsg"] = "Đã xóa thông báo";
        }
        return RedirectToAction("Notifications");
    }

    // 5. EVENTS
    public IActionResult Events()
    {
        var list = _db.Events.OrderByDescending(e => e.Id).ToList();
        return View(list);
    }

    [HttpPost]
    public IActionResult SaveEvent(Event model)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Thiếu thông tin";
            TempData["ToastMsg"] = "Tên sự kiện / khuyến mãi không được để trống!";
            return RedirectToAction("Events");
        }

        if (model.Id == 0)
        {
            _db.Events.Add(model);
            _db.Notifications.Add(new Notification
            {
                UserId = null,
                Title = $"Khuyến mãi / Sale mới: {model.Name}",
                Content = string.IsNullOrWhiteSpace(model.Code)
                    ? $"Chương trình ưu đãi mới áp dụng đến {model.EndDate:dd/MM/yyyy}."
                    : $"Nhập mã {model.Code} để nhận ưu đãi. Hiệu lực đến {model.EndDate:dd/MM/yyyy}.",
                Date = DateTime.Now
            });
            TempData["ToastMsg"] = "Thêm sự kiện mới thành công!";
        }
        else
        {
            var existing = _db.Events.Find(model.Id);
            if (existing != null)
            {
                existing.Name = model.Name;
                existing.Code = model.Code;
                existing.EndDate = model.EndDate;
                existing.Status = model.Status;
            }
            TempData["ToastMsg"] = "Cập nhật sự kiện thành công!";
        }

        _db.SaveChanges();
        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Thành công!";
        return RedirectToAction("Events");
    }

    [HttpPost]
    public IActionResult DeleteEvent(int id)
    {
        var e = _db.Events.Find(id);
        if (e != null)
        {
            _db.Events.Remove(e);
            _db.SaveChanges();
            TempData["ToastType"] = "info";
            TempData["ToastTitle"] = "Đã xóa";
            TempData["ToastMsg"] = "Đã xóa sự kiện";
        }
        return RedirectToAction("Events");
    }

    // 7. ACCOUNT
    public IActionResult Account()
    {
        var email = User.Identity?.Name;
        var admin = _db.Users.FirstOrDefault(u => u.Email == email && u.Role == "admin")
            ?? _db.Users.FirstOrDefault(u => u.Role == "admin");
        return View(admin);
    }

    [HttpPost]
    public async Task<IActionResult> UpdateAccount(string name, string phone, string email, string? oldPass, string? newPass)
    {
        var userEmail = User.Identity?.Name;
        var admin = _db.Users.FirstOrDefault(u => u.Email == userEmail);
        if (admin == null) return NotFound();

        var cleanName = (name ?? "").Trim();
        var cleanEmail = (email ?? "").Trim().ToLower();
        var cleanPhone = (phone ?? "").Trim().Replace(" ", "").Replace(".", "").Replace("-", "");

        if (cleanName.Length < 2 || string.IsNullOrWhiteSpace(cleanEmail) || !cleanEmail.Contains('@'))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Thông tin không hợp lệ";
            TempData["ToastMsg"] = "Họ tên và Email Admin không được để trống hoặc sai định dạng.";
            return RedirectToAction("Account");
        }

        if (_db.Users.Any(u => u.Email.ToLower() == cleanEmail && u.Id != admin.Id))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Email đã tồn tại";
            TempData["ToastMsg"] = "Email mới đã được tài khoản khác sử dụng!";
            return RedirectToAction("Account");
        }

        bool emailChanged = !string.Equals(admin.Email, cleanEmail, StringComparison.OrdinalIgnoreCase);
        admin.Name = cleanName;
        admin.Phone = cleanPhone;
        admin.Email = cleanEmail;

        if (!string.IsNullOrEmpty(newPass))
        {
            if (string.IsNullOrEmpty(oldPass) || !_hasher.Verify(oldPass, admin.PasswordHash))
            {
                TempData["ToastType"] = "error";
                TempData["ToastTitle"] = "Lỗi mật khẩu";
                TempData["ToastMsg"] = "Mật khẩu cũ không chính xác.";
                return RedirectToAction("Account");
            }
            admin.PasswordHash = _hasher.Hash(newPass);
        }

        _db.SaveChanges();
        if (emailChanged)
        {
            await _auth.SignInAsync(admin, true);
        }

        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Thành công!";
        TempData["ToastMsg"] = "Thông tin tài khoản Admin đã được cập nhật.";
        return RedirectToAction("Account");
    }

    // 8. NEWS MANAGEMENT
    public IActionResult News()
    {
        var newsList = _db.News
            .Include(n => n.Author)
            .OrderByDescending(n => n.CreatedAt)
            .ToList();
        return View(newsList);
    }

    [HttpPost]
    public async Task<IActionResult> SaveNews(News model, IFormFile? imageFile)
    {
        if (string.IsNullOrWhiteSpace(model.Title))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Thiếu thông tin";
            TempData["ToastMsg"] = "Tiêu đề bản tin không được để trống.";
            return RedirectToAction("News");
        }

        var path = await _img.SaveAsync(imageFile);
        if (path != null) model.ImageUrl = path;

        var adminEmail = User.Identity?.Name;
        var adminUser = _db.Users.FirstOrDefault(u => u.Email == adminEmail);

        model.Content = SanitizeHtmlContent(model.Content);

        if (model.Id == 0)
        {
            model.AuthorId = adminUser?.Id;
            model.CreatedAt = DateTime.Now;
            model.Views = 0;
            if (string.IsNullOrWhiteSpace(model.Category)) model.Category = "Tin tức";
            _db.News.Add(model);
            TempData["ToastMsg"] = "Thêm bản tin mới thành công!";
        }
        else
        {
            var existing = _db.News.Find(model.Id);
            if (existing != null)
            {
                existing.Title = model.Title;
                existing.Category = string.IsNullOrWhiteSpace(model.Category) ? "Tin tức" : model.Category;
                existing.Summary = model.Summary;
                existing.Content = model.Content;
                if (!string.IsNullOrEmpty(model.ImageUrl)) existing.ImageUrl = model.ImageUrl;
                existing.UpdatedAt = DateTime.Now;
            }
            TempData["ToastMsg"] = "Cập nhật bản tin thành công!";
        }

        _db.SaveChanges();
        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Thành công!";
        return RedirectToAction("News");
    }

    [HttpPost]
    public IActionResult DeleteNews(int id)
    {
        var news = _db.News.Find(id);
        if (news != null)
        {
            _db.News.Remove(news);
            _db.SaveChanges();
            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "Đã xóa!";
            TempData["ToastMsg"] = "Đã xóa bản tin thành công.";
        }
        return RedirectToAction("News");
    }

    // 8. TEST DRIVES (LỊCH HẸN LÁI THỬ)
    public IActionResult TestDrives()
    {
        var bookings = _db.TestDriveBookings
            .Include(b => b.Car)
            .OrderByDescending(b => b.CreatedAt)
            .ToList();
        return View(bookings);
    }

    [HttpPost]
    public IActionResult UpdateTestDriveStatus(int id, string status)
    {
        var booking = _db.TestDriveBookings.Find(id);
        if (booking != null)
        {
            booking.Status = status;
            _db.SaveChanges();
            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "Thành công!";
            TempData["ToastMsg"] = $"Đã cập nhật trạng thái lịch hẹn #{booking.Id} thành: {status}";
        }
        return RedirectToAction("TestDrives");
    }

    [HttpPost]
    public IActionResult DeleteTestDrive(int id)
    {
        var booking = _db.TestDriveBookings.Find(id);
        if (booking != null)
        {
            _db.TestDriveBookings.Remove(booking);
            _db.SaveChanges();
            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "Đã xóa!";
            TempData["ToastMsg"] = "Đã xóa thông tin đăng ký lái thử.";
        }
        return RedirectToAction("TestDrives");
    }

    // ============================================================
    // 9. QUẢN LÝ KHÁCH HÀNG TIỀM NĂNG (MINI CRM / LEAD MANAGEMENT)
    // ============================================================
    public IActionResult Leads(string? stage, string? search)
    {
        var query = _db.CustomerLeads.AsQueryable();

        if (!string.IsNullOrWhiteSpace(stage))
        {
            query = query.Where(l => l.Stage == stage);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(l => l.FullName.ToLower().Contains(s) || l.PhoneNumber.Contains(s) || l.InterestedCarOrService.ToLower().Contains(s));
        }

        var leads = query.OrderByDescending(l => l.CreatedAt).ToList();
        ViewBag.CurrentStage = stage;
        ViewBag.CurrentSearch = search;
        ViewBag.TotalCount = _db.CustomerLeads.Count();
        ViewBag.NewCount = _db.CustomerLeads.Count(l => l.Stage == "Mới tiếp nhận");
        ViewBag.WonCount = _db.CustomerLeads.Count(l => l.Stage == "Đã chốt");

        return View(leads);
    }

    [HttpPost]
    public IActionResult UpdateLead(int id, string stage, string? assignedConsultant, string? notes)
    {
        var lead = _db.CustomerLeads.Find(id);
        if (lead != null)
        {
            lead.Stage = stage;
            if (!string.IsNullOrWhiteSpace(assignedConsultant)) lead.AssignedConsultant = assignedConsultant;
            if (notes != null) lead.Notes = notes;
            lead.UpdatedAt = DateTime.Now;
            _db.SaveChanges();

            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "Thành công!";
            TempData["ToastMsg"] = $"Đã cập nhật tiến độ Lead: {lead.FullName} ({lead.Stage})";
        }
        return RedirectToAction("Leads");
    }

    [HttpPost]
    public IActionResult DeleteLead(int id)
    {
        var lead = _db.CustomerLeads.Find(id);
        if (lead != null)
        {
            _db.CustomerLeads.Remove(lead);
            _db.SaveChanges();
            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "Đã xóa!";
            TempData["ToastMsg"] = "Đã xóa dữ liệu khách hàng tiềm năng.";
        }
        return RedirectToAction("Leads");
    }

    // ============================================================
    // QUẢN TRỊ ĐẶT CỌC XE & LỊCH BẢO DƯỠNG & ĐỊNH GIÁ XE CŨ
    // ============================================================
    public IActionResult Deposits()
    {
        var deposits = _db.CarDepositBookings
            .Include(d => d.Car)
            .OrderByDescending(d => d.CreatedAt)
            .ToList();
        return View(deposits);
    }

    [HttpPost]
    public IActionResult UpdateDepositStatus(int id, string paymentStatus, string? vinNote = null)
    {
        var deposit = _db.CarDepositBookings.Find(id);
        if (deposit != null)
        {
            var prevStatus = deposit.PaymentStatus;
            deposit.PaymentStatus = paymentStatus;
            if (!string.IsNullOrWhiteSpace(vinNote))
            {
                deposit.Note = string.IsNullOrWhiteSpace(deposit.Note)
                    ? $"[VIN/Giao xe: {vinNote}]"
                    : $"{deposit.Note} | [VIN/Giao xe: {vinNote}]";
            }

            if (deposit.CarId.HasValue)
            {
                var car = _db.Cars.Find(deposit.CarId.Value);
                if (car != null)
                {
                    var isCancelled = paymentStatus == "Đã hủy" || paymentStatus == "Đã hoàn cọc";
                    var wasCancelled = prevStatus == "Đã hủy" || prevStatus == "Đã hoàn cọc";
                    if (isCancelled && !wasCancelled)
                    {
                        car.Stock += 1;
                    }
                    else if (!isCancelled && wasCancelled && car.Stock > 0)
                    {
                        car.Stock -= 1;
                    }
                    car.Status = car.Stock == 0 ? "Tạm hết hàng" : (car.Stock < 3 ? "Đặt trước" : "Sẵn sàng giao");
                }
            }

            _db.SaveChanges();
            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "Thành công!";
            TempData["ToastMsg"] = $"Đã cập nhật trạng thái cọc #{deposit.DepositCode}: {paymentStatus}";
        }
        return RedirectToAction("Deposits");
    }

    [HttpPost]
    public async Task<IActionResult> UpdatePurchaseProcedure(int id, int purchaseStep, string? assignedVin, string? licensePlateAssigned, DateTime? deliveryDate)
    {
        var dep = _db.CarDepositBookings.Find(id);
        if (dep != null)
        {
            dep.PurchaseStep = Math.Clamp(purchaseStep, 1, 5);
            if (!string.IsNullOrWhiteSpace(assignedVin))
            {
                dep.AssignedVin = assignedVin.Trim().ToUpper();
                var unit = _db.VehicleUnits.FirstOrDefault(v => v.VinNumber == dep.AssignedVin);
                if (unit != null)
                {
                    unit.CarDepositBookingId = dep.Id;
                    unit.Status = dep.PurchaseStep == 5 ? "Đã bán" : "Đã giữ chỗ";
                }
            }
            if (!string.IsNullOrWhiteSpace(licensePlateAssigned))
                dep.LicensePlateAssigned = licensePlateAssigned.Trim().ToUpper();
            if (deliveryDate.HasValue)
                dep.DeliveryDate = deliveryDate.Value;
            if (dep.PurchaseStep >= 4)
                dep.RemainingPaid = true;

            if (dep.UserId.HasValue)
            {
                var stepName = dep.PurchaseStep switch
                {
                    1 => "Bước 1: Đặt cọc giữ VIN",
                    2 => "Bước 2: Hồ sơ pháp lý & Ký hợp đồng",
                    3 => "Bước 3: Thanh toán đợt 2 / Giải ngân",
                    4 => $"Bước 4: Đăng ký biển số ({dep.LicensePlateAssigned ?? "Đang xử lý"})",
                    5 => "Bước 5: Kiểm tra PDI & Bàn giao xe",
                    _ => "Đang xử lý"
                };
                _db.Notifications.Add(new Notification
                {
                    UserId = dep.UserId,
                    Title = $"Cập nhật thủ tục mua xe #{dep.DepositCode}",
                    Content = $"Hồ sơ mua xe {dep.CarName} đã chuyển sang {stepName}.",
                    Date = DateTime.Now
                });
            }
            _db.SaveChanges();
            await _notify.SendSmsOrZaloZnsAsync(dep.PhoneNumber, "Cập nhật tiến độ mua xe",
                $"Hồ sơ mua xe {dep.CarName} (#{dep.DepositCode}) đã chuyển sang Bước {dep.PurchaseStep}/5.");
            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "Đã cập nhật thủ tục";
            TempData["ToastMsg"] = $"Hồ sơ #{dep.DepositCode} → Bước {dep.PurchaseStep}/5.";
        }
        return RedirectToAction("Deposits");
    }

    // ============================================================
    // QUẢN LÝ ĐƠN HÀNG & XUẤT BÁO CÁO EXCEL (CLOSEDXML)
    // ============================================================
    public IActionResult Orders(string? status, string? search)
    {
        var query = _db.Orders.Include(o => o.Items).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(o => o.Status == status);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(o => o.OrderCode.ToLower().Contains(s) || o.RecipientName.ToLower().Contains(s) || o.RecipientPhone.Contains(s));
        }

        ViewBag.CurrentStatus = status;
        ViewBag.Search = search;
        return View(query.OrderByDescending(o => o.CreatedAt).ToList());
    }

    [HttpPost]
    public IActionResult UpdateOrderStatus(int id, string status)
    {
        var order = _db.Orders.Include(o => o.Items).FirstOrDefault(o => o.Id == id);
        if (order != null)
        {
            var prev = order.Status;
            order.Status = status;

            if (status == "Đã hủy" && prev != "Đã hủy")
            {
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
            }

            if (order.UserId.HasValue)
            {
                _db.Notifications.Add(new Notification
                {
                    UserId = order.UserId,
                    Title = $"Cập nhật đơn hàng {order.OrderCode}",
                    Content = $"Đơn hàng {order.OrderCode} của bạn đã chuyển sang trạng thái: {status}.",
                    Date = DateTime.Now
                });
            }

            _db.SaveChanges();
            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "Đã cập nhật đơn hàng";
            TempData["ToastMsg"] = $"Đơn {order.OrderCode} → {status}";
        }
        return RedirectToAction("Orders");
    }

    public IActionResult ExportOrdersExcel()
    {
        var orders = _db.Orders.Include(o => o.Items).OrderByDescending(o => o.CreatedAt).ToList();
        using var wb = new ClosedXML.Excel.XLWorkbook();
        var ws = wb.Worksheets.Add("DonHang");
        ws.Cell(1, 1).Value = "Mã Đơn";
        ws.Cell(1, 2).Value = "Khách Hàng";
        ws.Cell(1, 3).Value = "SĐT";
        ws.Cell(1, 4).Value = "Địa Chỉ";
        ws.Cell(1, 5).Value = "Thanh Toán";
        ws.Cell(1, 6).Value = "Trạng Thái";
        ws.Cell(1, 7).Value = "Tổng Tiền (VNĐ)";
        ws.Cell(1, 8).Value = "Ngày Đặt";
        ws.Row(1).Style.Font.Bold = true;

        int row = 2;
        foreach (var o in orders)
        {
            ws.Cell(row, 1).Value = SanitizeExcelCell(o.OrderCode);
            ws.Cell(row, 2).Value = SanitizeExcelCell(o.RecipientName);
            ws.Cell(row, 3).Value = SanitizeExcelCell(o.RecipientPhone);
            ws.Cell(row, 4).Value = SanitizeExcelCell($"{o.Address}, {o.District}, {o.Province}");
            ws.Cell(row, 5).Value = SanitizeExcelCell(o.Payment);
            ws.Cell(row, 6).Value = SanitizeExcelCell(o.Status);
            ws.Cell(row, 7).Value = o.Total;
            ws.Cell(row, 8).Value = o.CreatedAt.ToString("dd/MM/yyyy HH:mm");
            row++;
        }
        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"BaoCao_DonHang_{DateTime.Now:yyyyMMdd}.xlsx");
    }

    public IActionResult ExportDepositsExcel()
    {
        var deposits = _db.CarDepositBookings.OrderByDescending(d => d.CreatedAt).ToList();
        using var wb = new ClosedXML.Excel.XLWorkbook();
        var ws = wb.Worksheets.Add("DatCocXe");
        ws.Cell(1, 1).Value = "Mã Cọc";
        ws.Cell(1, 2).Value = "Khách Hàng";
        ws.Cell(1, 3).Value = "SĐT";
        ws.Cell(1, 4).Value = "Mẫu Xe";
        ws.Cell(1, 5).Value = "Màu Sắc";
        ws.Cell(1, 6).Value = "Tiền Cọc (VNĐ)";
        ws.Cell(1, 7).Value = "Trạng Thái";
        ws.Cell(1, 8).Value = "Ngày Tạo";
        ws.Row(1).Style.Font.Bold = true;

        int row = 2;
        foreach (var d in deposits)
        {
            ws.Cell(row, 1).Value = SanitizeExcelCell(d.DepositCode);
            ws.Cell(row, 2).Value = SanitizeExcelCell(d.CustomerName);
            ws.Cell(row, 3).Value = SanitizeExcelCell(d.PhoneNumber);
            ws.Cell(row, 4).Value = SanitizeExcelCell(d.CarName);
            ws.Cell(row, 5).Value = SanitizeExcelCell(d.CarColor ?? "");
            ws.Cell(row, 6).Value = d.DepositAmount;
            ws.Cell(row, 7).Value = SanitizeExcelCell(d.PaymentStatus);
            ws.Cell(row, 8).Value = d.CreatedAt.ToString("dd/MM/yyyy HH:mm");
            row++;
        }
        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"BaoCao_DatCocXe_{DateTime.Now:yyyyMMdd}.xlsx");
    }

    // ============================================================
    // QUẢN LÝ ĐÁNH GIÁ & NHẬN XÉT KHÁCH HÀNG
    // ============================================================
    public IActionResult Reviews()
    {
        var reviews = _db.ProductReviews.OrderByDescending(r => r.CreatedAt).ToList();
        return View(reviews);
    }

    [HttpPost]
    public IActionResult ToggleReview(int id)
    {
        var r = _db.ProductReviews.Find(id);
        if (r != null)
        {
            r.IsApproved = !r.IsApproved;
            _db.SaveChanges();
            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "Đã cập nhật";
            TempData["ToastMsg"] = r.IsApproved ? "Đã hiển thị đánh giá." : "Đã ẩn đánh giá.";
        }
        return RedirectToAction("Reviews");
    }

    [HttpPost]
    public IActionResult DeleteReview(int id)
    {
        var r = _db.ProductReviews.Find(id);
        if (r != null)
        {
            _db.ProductReviews.Remove(r);
            _db.SaveChanges();
            TempData["ToastType"] = "info";
            TempData["ToastTitle"] = "Đã xóa";
            TempData["ToastMsg"] = "Đã xóa đánh giá.";
        }
        return RedirectToAction("Reviews");
    }

    public IActionResult ServiceAppointments()
    {
        var apps = _db.ServiceAppointments
            .OrderByDescending(s => s.CreatedAt)
            .ToList();
        return View(apps);
    }

    [HttpPost]
    public async Task<IActionResult> UpdateServiceAppointmentStatus(int id, string status)
    {
        var app = _db.ServiceAppointments.Find(id);
        if (app != null)
        {
            app.Status = status;

            if (status == "Đã hoàn thành")
            {
                var performedText = string.IsNullOrWhiteSpace(app.CustomerNotes)
                    ? app.ServicePackage
                    : $"{app.ServicePackage} ({app.CustomerNotes})";

                bool existsInHistory = _db.ServiceHistoryRecords.Any(h =>
                    h.ServiceAppointmentId == app.Id ||
                    (h.LicensePlate == app.LicensePlate &&
                     h.ServiceDate.Date == app.AppointmentDate.Date &&
                     h.ServicePerformed == performedText));

                if (!existsInHistory)
                {
                    _db.ServiceHistoryRecords.Add(new ServiceHistoryRecord
                    {
                        UserId = app.UserId,
                        ServiceAppointmentId = app.Id,
                        LicensePlate = app.LicensePlate.Trim().ToUpper(),
                        CarModel = app.CarBrandAndModel,
                        CustomerName = app.CustomerName,
                        PhoneNumber = app.PhoneNumber,
                        ServiceDate = app.AppointmentDate,
                        MileageKm = 0,
                        ServicePerformed = performedText,
                        TechnicianName = "KTV AutoGarage",
                        NextServiceRecommendation = "Kiểm tra định kỳ sau 5.000 km hoặc 6 tháng",
                        CreatedAt = DateTime.Now
                    });
                }
            }

            if (app.UserId.HasValue)
            {
                _db.Notifications.Add(new Notification
                {
                    UserId = app.UserId,
                    Title = $"Cập nhật lịch bảo dưỡng ({app.LicensePlate})",
                    Content = $"Lịch bảo dưỡng xe {app.CarBrandAndModel} ngày {app.AppointmentDate:dd/MM/yyyy} ({app.TimeSlot}) đã chuyển sang trạng thái: {status}.",
                    Date = DateTime.Now
                });
            }
            _db.SaveChanges();
            await _notify.SendSmsOrZaloZnsAsync(app.PhoneNumber, "Cập nhật lịch bảo dưỡng",
                $"Lịch bảo dưỡng xe {app.LicensePlate} ngày {app.AppointmentDate:dd/MM/yyyy} đã chuyển sang trạng thái: {status}.");
            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "Thành công!";
            TempData["ToastMsg"] = status == "Đã hoàn thành"
                ? $"Đã hoàn thành lịch hẹn #{app.LicensePlate} và tự động chuyển sang Lịch sử bảo dưỡng!"
                : $"Đã cập nhật lịch bảo dưỡng xe #{app.LicensePlate}: {status}";
        }
        return RedirectToAction("ServiceAppointments");
    }

    public IActionResult TradeIns()
    {
        var tradeIns = _db.TradeInValuations
            .OrderByDescending(t => t.CreatedAt)
            .ToList();
        return View(tradeIns);
    }

    [HttpPost]
    public async Task<IActionResult> UpdateTradeInStatus(int id, string status, decimal? estimatedPrice, string? adminNote, string? inspectionScore = null)
    {
        var tradeIn = _db.TradeInValuations.Find(id);
        if (tradeIn != null)
        {
            tradeIn.Status = status;
            if (estimatedPrice.HasValue)
            {
                if (estimatedPrice.Value < 0)
                {
                    TempData["ToastType"] = "warning";
                    TempData["ToastTitle"] = "Giá thẩm định không hợp lệ";
                    TempData["ToastMsg"] = "Giá đề xuất thẩm định phải lớn hơn 0!";
                    return RedirectToAction("TradeIns");
                }
                tradeIn.EstimatedPrice = estimatedPrice.Value;
            }
            if (adminNote != null) tradeIn.AdminNote = adminNote;
            if (inspectionScore != null) tradeIn.InspectionScore = inspectionScore;
            if (tradeIn.UserId.HasValue)
            {
                var priceText = tradeIn.EstimatedPrice.HasValue && tradeIn.EstimatedPrice.Value > 0
                    ? $" Giá đề xuất: {tradeIn.EstimatedPrice.Value:N0} đ."
                    : "";
                _db.Notifications.Add(new Notification
                {
                    UserId = tradeIn.UserId,
                    Title = $"Kết quả định giá xe {tradeIn.CurrentBrand} {tradeIn.CurrentModel}",
                    Content = $"Hồ sơ thu cũ đổi mới của bạn đã chuyển sang trạng thái: {status}.{priceText}",
                    Date = DateTime.Now
                });
            }
            _db.SaveChanges();
            var priceInfo = tradeIn.EstimatedPrice.HasValue && tradeIn.EstimatedPrice.Value > 0
                ? $" Giá thu mua đề xuất: {tradeIn.EstimatedPrice.Value:N0} đ."
                : "";
            await _notify.SendEmailAsync(tradeIn.Email, $"[AutoGarage] Kết quả thẩm định xe {tradeIn.CurrentBrand} {tradeIn.CurrentModel}",
                $"<p>Xin chào <strong>{tradeIn.CustomerName}</strong>,</p><p>Hồ sơ định giá xe của bạn đã cập nhật trạng thái: <strong>{status}</strong>.{priceInfo}</p><p>{tradeIn.AdminNote}</p>");
            await _notify.SendSmsOrZaloZnsAsync(tradeIn.PhoneNumber, "Kết quả định giá xe cũ",
                $"Hồ sơ xe {tradeIn.CurrentBrand} {tradeIn.CurrentModel}: {status}.{priceInfo}");
            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "Thành công!";
            TempData["ToastMsg"] = $"Đã cập nhật hồ sơ thẩm định xe: {tradeIn.CurrentBrand} {tradeIn.CurrentModel}";
        }
        return RedirectToAction("TradeIns");
    }

    // ============================================================
    // QUẢN LÝ TÀI KHOẢN KHÁCH HÀNG & NHÂN VIÊN
    // ============================================================
    public IActionResult Users(string? search)
    {
        var query = _db.Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(u => u.Name.ToLower().Contains(s) || u.Email.ToLower().Contains(s) || u.Phone.Contains(s));
        }
        ViewBag.Search = search;
        return View(query.OrderByDescending(u => u.CreatedAt).ToList());
    }

    [HttpPost]
    public IActionResult ToggleUserRole(int id)
    {
        var u = _db.Users.Find(id);
        if (u != null && u.Email != User.Identity?.Name)
        {
            u.Role = u.Role == "admin" ? "customer" : "admin";
            _db.SaveChanges();
            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "Đã đổi vai trò";
            TempData["ToastMsg"] = $"Tài khoản {u.Email} → {u.Role}";
        }
        return RedirectToAction("Users");
    }

    [HttpPost]
    public IActionResult DeleteUser(int id)
    {
        var u = _db.Users.Find(id);
        if (u != null && u.Email != User.Identity?.Name)
        {
            var histRows = _db.ServiceHistoryRecords.Where(h => h.UserId == u.Id).ToList();
            foreach (var h in histRows) h.UserId = null;
            _db.Users.Remove(u);
            _db.SaveChanges();
            TempData["ToastType"] = "info";
            TempData["ToastTitle"] = "Đã xóa tài khoản";
            TempData["ToastMsg"] = $"Đã xóa tài khoản {u.Email}";
        }
        return RedirectToAction("Users");
    }

    // ============================================================
    // QUẢN LÝ LỊCH SỬ BẢO DƯỠNG (TRA CỨU VIN / BIỂN SỐ)
    // ============================================================
    public IActionResult ServiceHistory(string? search)
    {
        var query = _db.ServiceHistoryRecords.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(r => r.LicensePlate.ToLower().Contains(s) || (r.VinNumber != null && r.VinNumber.ToLower().Contains(s)) || r.CustomerName.ToLower().Contains(s));
        }
        ViewBag.Search = search;
        return View(query.OrderByDescending(r => r.ServiceDate).ToList());
    }

    [HttpPost]
    public IActionResult SaveServiceHistory(ServiceHistoryRecord model)
    {
        if (string.IsNullOrWhiteSpace(model.LicensePlate) || string.IsNullOrWhiteSpace(model.ServicePerformed))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Thiếu thông tin";
            TempData["ToastMsg"] = "Biển số xe và hạng mục thực hiện không được để trống!";
            return RedirectToAction("ServiceHistory");
        }
        if (model.MileageKm < 0 || model.TotalCost < 0)
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Dữ liệu không hợp lệ";
            TempData["ToastMsg"] = "Số ODO (Km) và Tổng chi phí không được là số âm!";
            return RedirectToAction("ServiceHistory");
        }

        model.LicensePlate = model.LicensePlate.Trim().ToUpper();
        model.VinNumber = model.VinNumber?.Trim().ToUpper();
        if (model.Id == 0)
        {
            model.CreatedAt = DateTime.Now;
            _db.ServiceHistoryRecords.Add(model);
            TempData["ToastMsg"] = $"Đã thêm hồ sơ bảo dưỡng cho xe {model.LicensePlate}.";
        }
        else
        {
            var existing = _db.ServiceHistoryRecords.Find(model.Id);
            if (existing != null)
            {
                existing.LicensePlate = model.LicensePlate;
                existing.VinNumber = model.VinNumber;
                existing.CarModel = model.CarModel;
                existing.CustomerName = model.CustomerName;
                existing.PhoneNumber = model.PhoneNumber;
                existing.ServiceDate = model.ServiceDate;
                existing.MileageKm = model.MileageKm;
                existing.ServicePerformed = model.ServicePerformed;
                existing.PartsReplaced = model.PartsReplaced;
                existing.TotalCost = model.TotalCost;
                existing.TechnicianName = model.TechnicianName;
                existing.NextServiceRecommendation = model.NextServiceRecommendation;
            }
            TempData["ToastMsg"] = $"Đã cập nhật hồ sơ bảo dưỡng {model.LicensePlate}.";
        }
        _db.SaveChanges();
        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Thành công!";
        return RedirectToAction("ServiceHistory");
    }

    [HttpPost]
    public IActionResult PreviewCarsExcel(IFormFile? excelFile)
    {
        if (excelFile is not { Length: > 0 })
            return Json(new { ok = false, message = "Vui lòng chọn file Excel (.xlsx hoặc .csv)!" });

        var parsed = _excel.ParseCarsSmart(excelFile.OpenReadStream(), excelFile.FileName);
        if (!parsed.Any())
            return Json(new { ok = false, message = "Không đọc được dữ liệu xe. Vui lòng kiểm tra định dạng file .xlsx hoặc .csv (UTF-8)!" });

        var (newCars, dupCars) = SplitNewAndDuplicateCars(parsed);
        var dupSet = dupCars.ToHashSet();

        var items = parsed.Select(c => new
        {
            c.Name,
            c.Brand,
            c.Price,
            c.Year,
            c.Engine,
            c.Fuel,
            c.Seats,
            c.Transmission,
            c.Origin,
            c.Power,
            c.Torque,
            c.Drivetrain,
            c.Dimensions,
            c.Wheelbase,
            c.GroundClearance,
            c.FuelConsumption,
            c.SafetyFeatures,
            c.Description,
            c.ImageUrl,
            c.VinPrefix,
            isDuplicate = dupSet.Contains(c)
        }).ToList();

        return Json(new
        {
            ok = true,
            items,
            newCount = newCars.Count,
            duplicateCount = dupCars.Count
        });
    }

    [HttpPost]
    public IActionResult PreviewAccessoriesExcel(IFormFile? excelFile)
    {
        if (excelFile is not { Length: > 0 })
            return Json(new { ok = false, message = "Vui lòng chọn file Excel (.xlsx hoặc .csv)!" });

        var items = _excel.ParseAccessoriesSmart(excelFile.OpenReadStream(), excelFile.FileName);
        if (!items.Any())
            return Json(new { ok = false, message = "Không đọc được dữ liệu phụ kiện. Vui lòng kiểm tra định dạng file .xlsx hoặc .csv (UTF-8)!" });
        return Json(new { ok = true, items });
    }

    [HttpPost]
    public IActionResult DeleteServiceHistory(int id)
    {
        var rec = _db.ServiceHistoryRecords.Find(id);
        if (rec != null)
        {
            _db.ServiceHistoryRecords.Remove(rec);
            _db.SaveChanges();
            TempData["ToastType"] = "info";
            TempData["ToastTitle"] = "Đã xóa";
            TempData["ToastMsg"] = "Đã xóa bản ghi lịch sử bảo dưỡng.";
        }
        return RedirectToAction("ServiceHistory");
    }

    // ============================================================
    // CHAT TRỰC TUYẾN 2 CHIỀU (ADMIN <-> KHÁCH HÀNG)
    // ============================================================
    public IActionResult Chat()
    {
        return View();
    }

    [HttpGet]
    public IActionResult GetChatSessions()
    {
        var allMsgs = _db.ChatMessages.AsNoTracking()
            .Where(m => m.SessionId.StartsWith("staff_user_"))
            .OrderByDescending(m => m.Time)
            .Take(500)
            .ToList();

        var users = _db.Users.AsNoTracking().ToDictionary(u => u.Id, u => u);

        var sessions = allMsgs
            .GroupBy(m => m.SessionId)
            .Select(g =>
            {
                var latest = g.First();
                var customerMsg = g.FirstOrDefault(x => x.From == "customer") ?? latest;
                User? u = customerMsg.UserId.HasValue && users.TryGetValue(customerMsg.UserId.Value, out var found) ? found : null;
                return new
                {
                    sessionId = g.Key,
                    customerName = u?.Name ?? customerMsg.Sender,
                    customerEmail = u?.Email ?? customerMsg.SenderEmail ?? "",
                    lastMessage = latest.Text.Length > 45 ? latest.Text[..45] + "..." : latest.Text,
                    lastTime = latest.Time.ToString("HH:mm dd/MM")
                };
            })
            .ToList();

        return Json(new { sessions });
    }

    [HttpGet]
    public IActionResult GetSessionMessages(string sessionId)
    {
        var messages = _db.ChatMessages.AsNoTracking()
            .Where(m => m.SessionId == sessionId)
            .OrderBy(m => m.Time)
            .Select(m => new
            {
                m.Id,
                m.From,
                m.Sender,
                m.Text,
                Time = m.Time.ToString("HH:mm")
            })
            .ToList();
        return Json(new { messages });
    }

    [HttpPost]
    public IActionResult SendAdminMessage(string sessionId, string text)
    {
        if (string.IsNullOrWhiteSpace(sessionId) || string.IsNullOrWhiteSpace(text))
            return BadRequest(new { ok = false });

        var cleanText = text.Trim();
        if (cleanText.Length > 1000)
            return BadRequest(new { ok = false, message = "Tin nhắn tối đa 1000 ký tự." });

        var existingUserId = _db.ChatMessages
            .Where(m => m.SessionId == sessionId && m.UserId.HasValue)
            .Select(m => m.UserId)
            .FirstOrDefault();

        var adminName = User.FindFirst("DisplayName")?.Value ?? "Tư vấn viên AutoGarage";
        _db.ChatMessages.Add(new ChatMessage
        {
            SessionId = sessionId,
            UserId = existingUserId,
            From = "admin",
            Sender = adminName,
            SenderEmail = User.Identity?.Name,
            Text = text.Trim(),
            Time = DateTime.Now
        });
        _db.SaveChanges();
        return Json(new { ok = true });
    }

    // ============================================================
    // QUẢN LÝ ĐẠI LÝ / SHOWROOM & GOOGLE MAPS
    // ============================================================
    public IActionResult Dealers()
    {
        var list = _db.Dealers.OrderBy(d => d.Id).ToList();
        return View(list);
    }

    [HttpPost]
    public IActionResult SaveDealer(Dealer model)
    {
        if (string.IsNullOrWhiteSpace(model.Name) || string.IsNullOrWhiteSpace(model.Address))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Thiếu thông tin";
            TempData["ToastMsg"] = "Tên và Địa chỉ đại lý không được để trống!";
            return RedirectToAction("Dealers");
        }
        if (model.Latitude < -90 || model.Latitude > 90 || model.Longitude < -180 || model.Longitude > 180)
        {
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Tọa độ không hợp lệ";
            TempData["ToastMsg"] = "Vĩ độ phải từ -90 đến 90 và Kinh độ phải từ -180 đến 180!";
            return RedirectToAction("Dealers");
        }

        if (model.Id == 0)
        {
            model.CreatedAt = DateTime.Now;
            _db.Dealers.Add(model);
            TempData["ToastMsg"] = $"Đã thêm đại lý {model.Name}.";
        }
        else
        {
            var existing = _db.Dealers.Find(model.Id);
            if (existing != null)
            {
                existing.Name = model.Name;
                existing.City = model.City;
                existing.Address = model.Address;
                existing.Phone = model.Phone;
                existing.WorkingHours = model.WorkingHours;
                existing.Latitude = model.Latitude;
                existing.Longitude = model.Longitude;
                existing.IsActive = model.IsActive;
            }
            TempData["ToastMsg"] = $"Đã cập nhật đại lý {model.Name}.";
        }
        _db.SaveChanges();
        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Thành công!";
        return RedirectToAction("Dealers");
    }

    [HttpPost]
    public IActionResult DeleteDealer(int id)
    {
        var d = _db.Dealers.Find(id);
        if (d != null)
        {
            _db.Dealers.Remove(d);
            _db.SaveChanges();
            TempData["ToastType"] = "info";
            TempData["ToastTitle"] = "Đã xóa";
            TempData["ToastMsg"] = $"Đã xóa đại lý {d.Name}.";
        }
        return RedirectToAction("Dealers");
    }

    // ============================================================
    // QUẢN LÝ XE VẬT LÝ THEO SỐ KHUNG (VIN)
    // ============================================================
    public IActionResult VehicleUnits(string? search)
    {
        var query = _db.VehicleUnits
            .Include(v => v.Car)
            .Include(v => v.Dealer)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(v =>
                v.VinNumber.ToLower().Contains(s) ||
                (v.EngineNumber != null && v.EngineNumber.ToLower().Contains(s)) ||
                (v.Car != null && v.Car.Name.ToLower().Contains(s)));
        }

        ViewBag.Search = search;
        ViewBag.Cars = _db.Cars.AsNoTracking().OrderBy(c => c.Name).ToList();
        ViewBag.Dealers = _db.Dealers.AsNoTracking().Where(d => d.IsActive).OrderBy(d => d.Name).ToList();
        return View(query.OrderByDescending(v => v.Id).ToList());
    }

    [HttpPost]
    public IActionResult SaveVehicleUnit(VehicleUnit model)
    {
        if (string.IsNullOrWhiteSpace(model.VinNumber))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Thiếu số VIN";
            TempData["ToastMsg"] = "Số khung (VIN) không được để trống!";
            return RedirectToAction("VehicleUnits");
        }

        model.VinNumber = model.VinNumber.Trim().ToUpper();
        if (model.Id == 0)
        {
            if (_db.VehicleUnits.Any(v => v.VinNumber == model.VinNumber))
            {
                TempData["ToastType"] = "error";
                TempData["ToastTitle"] = "Trùng số VIN";
                TempData["ToastMsg"] = $"Số VIN {model.VinNumber} đã tồn tại trong kho!";
                return RedirectToAction("VehicleUnits");
            }
            model.CreatedAt = DateTime.Now;
            _db.VehicleUnits.Add(model);
            TempData["ToastMsg"] = $"Đã nhập xe số VIN {model.VinNumber}.";
        }
        else
        {
            if (_db.VehicleUnits.Any(v => v.VinNumber == model.VinNumber && v.Id != model.Id))
            {
                TempData["ToastType"] = "error";
                TempData["ToastTitle"] = "Trùng số VIN";
                TempData["ToastMsg"] = $"Số VIN {model.VinNumber} đã thuộc về một xe khác trong kho!";
                return RedirectToAction("VehicleUnits");
            }
            var existing = _db.VehicleUnits.Find(model.Id);
            if (existing != null)
            {
                existing.CarId = model.CarId;
                existing.DealerId = model.DealerId;
                existing.VinNumber = model.VinNumber;
                existing.EngineNumber = model.EngineNumber;
                existing.ExteriorColor = model.ExteriorColor;
                existing.InteriorColor = model.InteriorColor;
                existing.Status = model.Status;
                existing.ArrivalDate = model.ArrivalDate;
                existing.Note = model.Note;
            }
            TempData["ToastMsg"] = $"Đã cập nhật xe số VIN {model.VinNumber}.";
        }
        _db.SaveChanges();
        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Thành công!";
        return RedirectToAction("VehicleUnits");
    }

    [HttpPost]
    public IActionResult DeleteVehicleUnit(int id)
    {
        var u = _db.VehicleUnits.Find(id);
        if (u != null)
        {
            _db.VehicleUnits.Remove(u);
            _db.SaveChanges();
            TempData["ToastType"] = "info";
            TempData["ToastTitle"] = "Đã xóa";
            TempData["ToastMsg"] = $"Đã xóa xe VIN {u.VinNumber}.";
        }
        return RedirectToAction("VehicleUnits");
    }
}