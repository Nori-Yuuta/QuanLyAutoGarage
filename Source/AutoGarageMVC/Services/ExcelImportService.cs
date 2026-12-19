namespace AutoGarageMVC.Services;

using AutoGarageMVC.Models.Entities;
using ClosedXML.Excel;
using System.IO;
using System.Text.RegularExpressions;

public class ExcelImportService
{
    private static readonly string[] KnownBrands = new[]
    {
        "Ford", "Toyota", "Honda", "Mazda", "BMW", "Mercedes-Benz", "Mercedes",
        "Hyundai", "Kia", "VinFast", "Mitsubishi", "Suzuki", "Nissan", "Subaru",
        "Lexus", "Audi", "Porsche", "Volvo", "Peugeot", "Volkswagen", "Isuzu", "MG"
    };

    private static readonly string[] KnownAccessoryBrands = new[]
    {
        "Michelin", "Bridgestone", "Varta", "Bosch", "Brembo", "Castrol", "3M",
        "Pioneer", "Zestech", "Vietmap", "70mai", "Philips", "Osram", "Denso", "Thule"
    };

    public List<Dictionary<string, string>> ReadFirstSheet(Stream stream)
    {
        var result = new List<Dictionary<string, string>>();
        try
        {
            using var wb = new XLWorkbook(stream);
            var ws = wb.Worksheets.FirstOrDefault();
            if (ws == null) return result;

            var headers = ws.Row(1).CellsUsed().Select(c => c.GetString().Trim()).ToList();
            foreach (var row in ws.RowsUsed().Skip(1))
            {
                var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                bool hasAnyValue = false;
                for (int i = 0; i < headers.Count; i++)
                {
                    var val = row.Cell(i + 1).GetString().Trim();
                    if (!string.IsNullOrWhiteSpace(val)) hasAnyValue = true;
                    dict[headers[i]] = val;
                }
                if (hasAnyValue) result.Add(dict);
            }
        }
        catch
        {
            return new List<Dictionary<string, string>>();
        }
        return result;
    }

    public List<Car> ParseCarsSmart(Stream stream)
    {
        var rows = ReadFirstSheet(stream);
        var cars = new List<Car>();

        foreach (var r in rows)
        {
            var allText = string.Join(" | ", r.Values.Where(v => !string.IsNullOrWhiteSpace(v)));

            var name = Pick(r, "Tên xe", "Name", "Model", "Dòng xe", "Mẫu xe", "Sản phẩm") ?? "Xe Mới";
            var brand = Pick(r, "Hãng", "Hãng xe", "Brand", "Thương hiệu", "Nhà sản xuất");
            if (string.IsNullOrWhiteSpace(brand))
            {
                brand = KnownBrands.FirstOrDefault(b =>
                    name.Contains(b, StringComparison.OrdinalIgnoreCase) ||
                    allText.Contains(b, StringComparison.OrdinalIgnoreCase)) ?? "Khác";
            }
            if (brand.Equals("Mercedes", StringComparison.OrdinalIgnoreCase)) brand = "Mercedes-Benz";

            var price = Pick(r, "Giá", "Giá bán", "Giá niêm yết", "Price") ?? "0 ₫";
            decimal priceNumeric = 0;
            if (decimal.TryParse(Regex.Replace(price, @"[^\d]", ""), out var pNum) && pNum > 0)
            {
                priceNumeric = pNum;
                if (!price.Contains("₫") && !price.Contains("đ", StringComparison.OrdinalIgnoreCase))
                    price = pNum.ToString("N0") + " ₫";
            }

            var desc = Pick(r, "Mô tả", "Description", "Thông tin", "Chi tiết", "Thông số") ?? "";
            var combined = $"{name} {desc} {allText}";

            var yearStr = Pick(r, "Năm", "Năm SX", "Năm sản xuất", "Year");
            int year = int.TryParse(yearStr, out var y) ? y : ExtractYear(combined);

            var engine = Pick(r, "Động cơ", "Engine", "Máy")
                ?? MatchFirst(combined, @"(\d\.\d\s*L\s*(?:Bi-Turbo|Turbo|EcoBoost|Hybrid|i-VTEC|SkyActiv|Diesel|MIVEC|V6|V8|I4)?|\d\.\d\s*(?:Bi-Turbo|Turbo|EcoBoost|Hybrid))");

            var power = Pick(r, "Công suất", "Công suất cực đại", "Power")
                ?? MatchFirst(combined, @"(\d{2,4}\s*(?:mã lực|HP|PS|kW)(?:\s*/\s*[\d.,\-]+\s*rpm)?)");

            var torque = Pick(r, "Mô-men xoắn", "Mô-men xoắn cực đại", "Torque")
                ?? MatchFirst(combined, @"(\d{2,4}\s*Nm(?:\s*/\s*[\d.,\-]+\s*rpm)?)");

            var transmission = Pick(r, "Hộp số", "Transmission")
                ?? MatchFirst(combined, @"(Tự động\s*\d+\s*cấp|Số sàn\s*\d+\s*cấp|CVT|e-CVT|DCT|AT|MT)");

            var fuel = Pick(r, "Nhiên liệu", "Fuel")
                ?? InferFuel(combined);

            var drivetrain = Pick(r, "Hệ dẫn động", "Dẫn động", "Drivetrain")
                ?? MatchFirst(combined, @"\b(4WD|AWD|FWD|RWD|2WD|4x4|4x2)\b");

            var seatsStr = Pick(r, "Số chỗ", "Số chỗ ngồi", "Seats");
            int seats = int.TryParse(Regex.Replace(seatsStr ?? "", @"[^\d]", ""), out var s) && s > 0
                ? s
                : ExtractSeats(combined);

            var dimensions = Pick(r, "Kích thước", "Kích thước (DxRxC)", "Dimensions")
                ?? MatchFirst(combined, @"(\d{4}\s*[xX×]\s*\d{4}\s*[xX×]\s*\d{4}\s*(?:mm)?)");

            var wheelbase = Pick(r, "Chiều dài cơ sở", "Wheelbase");
            var clearance = Pick(r, "Khoảng sáng gầm", "Khoảng sáng gầm xe", "GroundClearance");
            var fuelCons = Pick(r, "Tiêu thụ nhiên liệu", "Mức tiêu thụ", "FuelConsumption")
                ?? MatchFirst(combined, @"(\d+[.,]\d+\s*L\s*/\s*100\s*km)");

            var origin = Pick(r, "Xuất xứ", "Origin") ?? InferOrigin(combined);
            var safety = Pick(r, "An toàn", "Hệ thống an toàn", "SafetyFeatures", "ADAS");
            var stockStr = Pick(r, "Tồn kho", "Số lượng", "Stock");
            int stock = int.TryParse(Regex.Replace(stockStr ?? "", @"[^\d]", ""), out var st) ? st : 5;
            var status = Pick(r, "Trạng thái", "Status");
            if (string.IsNullOrWhiteSpace(status))
                status = stock == 0 ? "Tạm hết hàng" : (stock < 3 ? "Đặt trước" : "Sẵn sàng giao");

            cars.Add(new Car
            {
                Name = name,
                Brand = brand,
                Price = price,
                PriceNumeric = priceNumeric,
                ImageUrl = Pick(r, "Hình", "Ảnh", "ImageUrl", "Image") ?? "",
                Year = year,
                Engine = engine,
                Fuel = fuel,
                Seats = seats,
                Transmission = transmission,
                Origin = origin,
                Power = power,
                Torque = torque,
                Drivetrain = drivetrain,
                Dimensions = dimensions,
                Wheelbase = wheelbase,
                GroundClearance = clearance,
                FuelConsumption = fuelCons,
                SafetyFeatures = safety,
                Description = string.IsNullOrWhiteSpace(desc) ? null : desc,
                Stock = stock,
                Status = status,
                VinPrefix = Pick(r, "VIN", "Mã VIN", "VinPrefix")
            });
        }
        return cars;
    }

    public List<Accessory> ParseAccessoriesSmart(Stream stream)
    {
        var rows = ReadFirstSheet(stream);
        var list = new List<Accessory>();

        foreach (var r in rows)
        {
            var allText = string.Join(" | ", r.Values.Where(v => !string.IsNullOrWhiteSpace(v)));
            var name = Pick(r, "Tên phụ kiện", "Tên sản phẩm", "Name", "Sản phẩm") ?? "Phụ Kiện Mới";
            var desc = Pick(r, "Mô tả", "Description", "Chi tiết", "Thông số") ?? "";
            var combined = $"{name} {desc} {allText}";

            var category = Pick(r, "Danh mục", "Loại", "Category") ?? InferAccessoryCategory(combined);
            var price = Pick(r, "Giá", "Giá bán", "Price") ?? "0 ₫";
            if (!price.Contains("₫") && !price.Contains("đ", StringComparison.OrdinalIgnoreCase) && decimal.TryParse(Regex.Replace(price, @"[^\d]", ""), out var pNum) && pNum > 0)
            {
                price = pNum.ToString("N0") + " ₫";
            }

            var brand = Pick(r, "Thương hiệu", "Hãng", "Brand")
                ?? KnownAccessoryBrands.FirstOrDefault(b => combined.Contains(b, StringComparison.OrdinalIgnoreCase));

            var stockStr = Pick(r, "Tồn kho", "Số lượng", "Stock");
            int stock = int.TryParse(Regex.Replace(stockStr ?? "", @"[^\d]", ""), out var st) ? st : 20;
            var status = Pick(r, "Trạng thái", "Status");
            if (string.IsNullOrWhiteSpace(status))
                status = stock == 0 ? "Tạm hết hàng" : (stock < 8 ? "Đặt trước" : "Còn hàng");

            list.Add(new Accessory
            {
                Name = name,
                Category = category,
                Price = price,
                ImageUrl = Pick(r, "Hình", "Ảnh", "ImageUrl", "Image") ?? "",
                Description = string.IsNullOrWhiteSpace(desc) ? null : desc,
                Material = Pick(r, "Chất liệu", "Material"),
                Warranty = Pick(r, "Bảo hành", "Warranty") ?? MatchFirst(combined, @"(Bảo hành\s*\d+\s*(?:năm|tháng)|\d+\s*(?:năm|tháng))"),
                Compat = Pick(r, "Tương thích", "Dòng xe", "Compat"),
                Brand = brand,
                Origin = Pick(r, "Xuất xứ", "Origin") ?? InferOrigin(combined),
                Dimensions = Pick(r, "Kích thước", "Quy cách", "Dimensions"),
                PowerOrCapacity = Pick(r, "Công suất", "Hiệu năng", "Dung lượng", "PowerOrCapacity") ?? MatchFirst(combined, @"(\d+\s*(?:W|V|Ah|GB|inch|MP))"),
                Installation = Pick(r, "Lắp đặt", "Kết nối", "Installation"),
                Features = Pick(r, "Tính năng", "Features"),
                Stock = stock,
                Status = status
            });
        }
        return list;
    }

    private static string? Pick(Dictionary<string, string> row, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (row.TryGetValue(k, out var val) && !string.IsNullOrWhiteSpace(val))
                return val.Trim();
        }
        foreach (var kv in row)
        {
            if (string.IsNullOrWhiteSpace(kv.Value)) continue;
            if (keys.Any(k => kv.Key.Contains(k, StringComparison.OrdinalIgnoreCase)))
                return kv.Value.Trim();
        }
        return null;
    }

    private static string? MatchFirst(string text, string pattern)
    {
        var m = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
        return m.Success ? m.Value.Trim() : null;
    }

    private static int ExtractYear(string text)
    {
        var m = Regex.Match(text, @"\b(201\d|202\d)\b");
        return m.Success && int.TryParse(m.Value, out var y) ? y : DateTime.UtcNow.Year;
    }

    private static int ExtractSeats(string text)
    {
        var m = Regex.Match(text, @"(\d{1,2})\s*chỗ", RegexOptions.IgnoreCase);
        return m.Success && int.TryParse(m.Groups[1].Value, out var s) ? s : 5;
    }

    private static string InferFuel(string text)
    {
        if (text.Contains("Hybrid", StringComparison.OrdinalIgnoreCase)) return "Hybrid";
        if (text.Contains("Điện", StringComparison.OrdinalIgnoreCase) || text.Contains("EV", StringComparison.OrdinalIgnoreCase)) return "Điện";
        if (text.Contains("Dầu", StringComparison.OrdinalIgnoreCase) || text.Contains("Diesel", StringComparison.OrdinalIgnoreCase)) return "Dầu (Diesel)";
        return "Xăng";
    }

    private static string? InferOrigin(string text)
    {
        var origins = new[] { "Thái Lan", "Việt Nam", "Nhật Bản", "Đức", "Mỹ", "Hàn Quốc", "Indonesia", "Trung Quốc", "Ý" };
        return origins.FirstOrDefault(o => text.Contains(o, StringComparison.OrdinalIgnoreCase));
    }

    private static string InferAccessoryCategory(string text)
    {
        if (Regex.IsMatch(text, @"camera|cảm biến|phanh|túi khí|cảnh báo|áp suất lốp|bơm", RegexOptions.IgnoreCase)) return "An toàn";
        if (Regex.IsMatch(text, @"lốp|ắc quy|động cơ|lọc|nhớt|giảm xóc|pô|đèn", RegexOptions.IgnoreCase)) return "Vận hành";
        if (Regex.IsMatch(text, @"bệ bước|cản|nắp thùng|mâm|la-zăng|phim cách nhiệt|bodykit|gương", RegexOptions.IgnoreCase)) return "Ngoại thất";
        return "Nội thất";
    }
}
