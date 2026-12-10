namespace AutoGarageMVC.Models;

using AutoGarageMVC.Models.Entities;
using AutoGarageMVC.Services;

public static class DbSeeder
{
    public static void Seed(AutoGarageDbContext db)
    {
        var hasher = new PasswordHasher();

        // 1. Seed Admin & Demo Customer
        if (!db.Users.Any(u => u.Role == "admin"))
        {
            db.Users.Add(new User
            {
                Name = "Quản Trị Viên",
                Email = "admin@autogarage.vn",
                Phone = "0999999999",
                PasswordHash = hasher.Hash("admin123"),
                Role = "admin"
            });
        }

        if (!db.Users.Any(u => u.Email == "khachhang@autogarage.vn"))
        {
            db.Users.Add(new User
            {
                Name = "Nguyễn Văn Khách",
                Email = "khachhang@autogarage.vn",
                Phone = "0901234567",
                PasswordHash = hasher.Hash("123456"),
                Role = "customer"
            });
        }
        db.SaveChanges();

        // 2. Seed Cars (với thông số kỹ thuật chuẩn Ford & ảnh thật)
        if (!db.Cars.Any())
        {
            db.Cars.AddRange(
                new Car
                {
                    Name = "Toyota Camry 2024",
                    Brand = "Toyota",
                    Price = "1.150.000.000 ₫",
                    ImageUrl = "https://images.unsplash.com/photo-1621007947382-bb3c3994e3fb?auto=format&fit=crop&w=900&q=80",
                    Year = 2024,
                    Engine = "2.5L Dynamic Force Hybrid I4 (A25A-FXS)",
                    Fuel = "Xăng / Hybrid",
                    Seats = 5,
                    Transmission = "Hộp số vô cấp E-CVT",
                    Origin = "Thái Lan / Nhật Bản",
                    Power = "208 mã lực (tổng hệ thống) / 5.700 vòng/phút",
                    Torque = "221 Nm (xăng) + 202 Nm (mô-tơ điện)",
                    Drivetrain = "Dẫn động cầu trước (FWD)",
                    Dimensions = "4.885 × 1.840 × 1.445 mm",
                    Wheelbase = "2.825 mm",
                    GroundClearance = "140 mm",
                    FuelConsumption = "4,6 L/100km (hỗn hợp)",
                    SafetyFeatures = "7 túi khí, Toyota Safety Sense (PCS, DRCC, LTA, AHB), Camera 360°, Cảnh báo điểm mù BSM",
                    Description = "Sedan hạng D sang trọng, tiết kiệm nhiên liệu vượt trội, an toàn 5 sao ASEAN NCAP."
                },
                new Car
                {
                    Name = "Honda CR-V 2024",
                    Brand = "Honda",
                    Price = "1.050.000.000 ₫",
                    ImageUrl = "https://images.unsplash.com/photo-1568844293986-8d0400bd4745?auto=format&fit=crop&w=900&q=80",
                    Year = 2024,
                    Engine = "1.5L DOHC VTEC Turbo 4 xi-lanh",
                    Fuel = "Xăng",
                    Seats = 7,
                    Transmission = "Vô cấp CVT",
                    Origin = "Thái Lan / Nhật Bản",
                    Power = "188 mã lực / 6.000 vòng/phút",
                    Torque = "240 Nm / 1.700 - 5.000 vòng/phút",
                    Drivetrain = "Dẫn động cầu trước (FWD)",
                    Dimensions = "4.691 × 1.866 × 1.681 mm",
                    Wheelbase = "2.701 mm",
                    GroundClearance = "198 mm",
                    FuelConsumption = "7,3 L/100km (hỗn hợp)",
                    SafetyFeatures = "8 túi khí, Honda SENSING (CMBS, ACC, LKAS, RDM, AHB), Camera LaneWatch",
                    Description = "SUV 7 chỗ đa dụng, phù hợp gia đình, khoang hành lý rộng rãi."
                },
                new Car
                {
                    Name = "Ford Ranger Wildtrak",
                    Brand = "Ford",
                    Price = "979.000.000 ₫",
                    ImageUrl = "https://images.unsplash.com/photo-1533473359331-0135ef1b58bf?auto=format&fit=crop&w=900&q=80",
                    Year = 2024,
                    Engine = "2.0L Bi-Turbo Diesel i4 TDCi",
                    Fuel = "Dầu",
                    Seats = 5,
                    Transmission = "Tự động 10 cấp (10AT)",
                    Origin = "Thái Lan / Mỹ",
                    Power = "210 PS (154 kW) / 3.750 vòng/phút",
                    Torque = "500 Nm / 1.750 - 2.000 vòng/phút",
                    Drivetrain = "2 cầu chủ động bán thời gian (4WD)",
                    Dimensions = "5.362 × 1.918 × 1.875 mm",
                    Wheelbase = "3.270 mm",
                    GroundClearance = "235 mm",
                    FuelConsumption = "7,6 L/100km (hỗn hợp)",
                    SafetyFeatures = "7 túi khí, Kiểm soát hành trình thích ứng (ACC), Hỗ trợ giữ làn đường, Phanh khẩn cấp tự động (AEB), Camera 360°",
                    Description = "Bán tải đa năng hàng đầu Việt Nam, khung gầm thép chịu lực, màn hình SYNC 4A 12 inch."
                },
                new Car
                {
                    Name = "Mazda CX-5 2024",
                    Brand = "Mazda",
                    Price = "880.000.000 ₫",
                    ImageUrl = "https://images.unsplash.com/photo-1549317661-bd32c8ce0db2?auto=format&fit=crop&w=900&q=80",
                    Year = 2024,
                    Engine = "2.0L SkyActiv-G 4 xi-lanh",
                    Fuel = "Xăng",
                    Seats = 5,
                    Transmission = "Tự động 6 cấp (SkyActiv-Drive)",
                    Origin = "Việt Nam / Nhật Bản",
                    Power = "154 mã lực / 6.000 vòng/phút",
                    Torque = "200 Nm / 4.000 vòng/phút",
                    Drivetrain = "Dẫn động cầu trước (FWD)",
                    Dimensions = "4.590 × 1.845 × 1.680 mm",
                    Wheelbase = "2.700 mm",
                    GroundClearance = "200 mm",
                    FuelConsumption = "6,9 L/100km (hỗn hợp)",
                    SafetyFeatures = "6 túi khí, i-Activsense (SCBS, BSM, RCTA, LDWS), Màn hình HUD, Camera 360°",
                    Description = "Crossover thiết kế KODO tinh tế, công nghệ kiểm soát gia tốc GVC Plus vận hành êm ái."
                },
                new Car
                {
                    Name = "BMW 320i 2024",
                    Brand = "BMW",
                    Price = "1.550.000.000 ₫",
                    ImageUrl = "https://images.unsplash.com/photo-1555215695-3004980ad54e?auto=format&fit=crop&w=900&q=80",
                    Year = 2024,
                    Engine = "2.0L TwinPower Turbo I4",
                    Fuel = "Xăng",
                    Seats = 5,
                    Transmission = "Tự động 8 cấp Steptronic",
                    Origin = "Đức",
                    Power = "184 mã lực / 5.000 - 6.500 vòng/phút",
                    Torque = "300 Nm / 1.350 - 4.000 vòng/phút",
                    Drivetrain = "Dẫn động cầu sau (RWD)",
                    Dimensions = "4.713 × 1.827 × 1.440 mm",
                    Wheelbase = "2.851 mm",
                    GroundClearance = "140 mm",
                    FuelConsumption = "6,5 L/100km (hỗn hợp)",
                    SafetyFeatures = "6 túi khí, Kiểm soát hành trình Cruise Control, Hỗ trợ đỗ xe tự động Parking Assistant, Phanh ABS/DSC",
                    Description = "Sedan thể thao hạng sang phân khúc D, phân bổ trọng lượng 50:50 cho cảm giác lái phấn khích."
                },
                new Car
                {
                    Name = "Mercedes C200 2024",
                    Brand = "Mercedes-Benz",
                    Price = "1.690.000.000 ₫",
                    ImageUrl = "https://images.unsplash.com/photo-1618843479313-40f8afb4b4d8?auto=format&fit=crop&w=900&q=80",
                    Year = 2024,
                    Engine = "1.5L I4 Tăng áp + EQ Boost (Mild-Hybrid 48V)",
                    Fuel = "Xăng",
                    Seats = 5,
                    Transmission = "Tự động 9 cấp 9G-TRONIC",
                    Origin = "Đức",
                    Power = "204 mã lực (+20 mã lực EQ Boost) / 5.800 - 6.100 vòng/phút",
                    Torque = "300 Nm / 1.800 - 4.000 vòng/phút",
                    Drivetrain = "Dẫn động cầu sau (RWD)",
                    Dimensions = "4.751 × 1.820 × 1.437 mm",
                    Wheelbase = "2.865 mm",
                    GroundClearance = "135 mm",
                    FuelConsumption = "6,8 L/100km (hỗn hợp)",
                    SafetyFeatures = "7 túi khí, Phanh phòng ngừa va chạm Active Brake Assist, Cảnh báo mất tập trung ATTENTION ASSIST, Camera lùi",
                    Description = "Sedan hạng sang thế hệ mới, nội thất lấy cảm hứng từ S-Class cùng công nghệ MBUX hiện đại."
                }
            );
            db.SaveChanges();
        }
        else
        {
            // Bổ sung thông số chuẩn Ford & ảnh mặc định cho các xe đã tồn tại trong DB nếu còn thiếu
            var existingCars = db.Cars.ToList();
            bool carsChanged = false;
            foreach (var c in existingCars)
            {
                if (c.ImageUrl != null && !c.ImageUrl.StartsWith("/") && !c.ImageUrl.StartsWith("http") && !c.ImageUrl.StartsWith("data:image/"))
                {
                    c.ImageUrl = null;
                    carsChanged = true;
                }

                var lower = (c.Name + " " + c.Brand).ToLower();
                if (string.IsNullOrWhiteSpace(c.Power))
                {
                    if (lower.Contains("camry"))
                    {
                        c.Engine = "2.5L Dynamic Force Hybrid I4 (A25A-FXS)";
                        c.Power = "208 mã lực / 5.700 vòng/phút";
                        c.Torque = "221 Nm + 202 Nm (Hybrid)";
                        c.Drivetrain = "Dẫn động cầu trước (FWD)";
                        c.Dimensions = "4.885 × 1.840 × 1.445 mm";
                        c.Wheelbase = "2.825 mm";
                        c.GroundClearance = "140 mm";
                        c.FuelConsumption = "4,6 L/100km (hỗn hợp)";
                        c.SafetyFeatures = "7 túi khí, Toyota Safety Sense, Camera 360°, Cảnh báo điểm mù BSM";
                        c.ImageUrl ??= "https://images.unsplash.com/photo-1621007947382-bb3c3994e3fb?auto=format&fit=crop&w=900&q=80";
                    }
                    else if (lower.Contains("cr-v") || lower.Contains("honda"))
                    {
                        c.Engine = "1.5L DOHC VTEC Turbo 4 xi-lanh";
                        c.Power = "188 mã lực / 6.000 vòng/phút";
                        c.Torque = "240 Nm / 1.700 - 5.000 vòng/phút";
                        c.Drivetrain = "Dẫn động cầu trước (FWD)";
                        c.Dimensions = "4.691 × 1.866 × 1.681 mm";
                        c.Wheelbase = "2.701 mm";
                        c.GroundClearance = "198 mm";
                        c.FuelConsumption = "7,3 L/100km (hỗn hợp)";
                        c.SafetyFeatures = "8 túi khí, Honda SENSING, Camera LaneWatch";
                        c.ImageUrl ??= "https://images.unsplash.com/photo-1568844293986-8d0400bd4745?auto=format&fit=crop&w=900&q=80";
                    }
                    else if (lower.Contains("ranger") || lower.Contains("ford"))
                    {
                        c.Engine = "2.0L Bi-Turbo Diesel i4 TDCi";
                        c.Power = "210 PS (154 kW) / 3.750 vòng/phút";
                        c.Torque = "500 Nm / 1.750 - 2.000 vòng/phút";
                        c.Drivetrain = "2 cầu chủ động (4WD)";
                        c.Dimensions = "5.362 × 1.918 × 1.875 mm";
                        c.Wheelbase = "3.270 mm";
                        c.GroundClearance = "235 mm";
                        c.FuelConsumption = "7,6 L/100km (hỗn hợp)";
                        c.SafetyFeatures = "7 túi khí, Kiểm soát hành trình thích ứng (ACC), Giữ làn đường, Phanh khẩn cấp AEB, Camera 360°";
                        c.ImageUrl ??= "https://images.unsplash.com/photo-1533473359331-0135ef1b58bf?auto=format&fit=crop&w=900&q=80";
                    }
                    else if (lower.Contains("cx-5") || lower.Contains("mazda"))
                    {
                        c.Engine = "2.0L SkyActiv-G 4 xi-lanh";
                        c.Power = "154 mã lực / 6.000 vòng/phút";
                        c.Torque = "200 Nm / 4.000 vòng/phút";
                        c.Drivetrain = "Dẫn động cầu trước (FWD)";
                        c.Dimensions = "4.590 × 1.845 × 1.680 mm";
                        c.Wheelbase = "2.700 mm";
                        c.GroundClearance = "200 mm";
                        c.FuelConsumption = "6,9 L/100km (hỗn hợp)";
                        c.SafetyFeatures = "6 túi khí, i-Activsense, Màn hình HUD, Camera 360°";
                        c.ImageUrl ??= "https://images.unsplash.com/photo-1549317661-bd32c8ce0db2?auto=format&fit=crop&w=900&q=80";
                    }
                    else if (lower.Contains("bmw") || lower.Contains("320i"))
                    {
                        c.Engine = "2.0L TwinPower Turbo I4";
                        c.Power = "184 mã lực / 5.000 - 6.500 vòng/phút";
                        c.Torque = "300 Nm / 1.350 - 4.000 vòng/phút";
                        c.Drivetrain = "Dẫn động cầu sau (RWD)";
                        c.Dimensions = "4.713 × 1.827 × 1.440 mm";
                        c.Wheelbase = "2.851 mm";
                        c.GroundClearance = "140 mm";
                        c.FuelConsumption = "6,5 L/100km (hỗn hợp)";
                        c.SafetyFeatures = "6 túi khí, Cruise Control, Parking Assistant, Phanh ABS/DSC";
                        c.ImageUrl ??= "https://images.unsplash.com/photo-1555215695-3004980ad54e?auto=format&fit=crop&w=900&q=80";
                    }
                    else
                    {
                        c.Engine ??= "1.5L I4 Tăng áp + EQ Boost";
                        c.Power = "204 mã lực / 5.800 - 6.100 vòng/phút";
                        c.Torque = "300 Nm / 1.800 - 4.000 vòng/phút";
                        c.Drivetrain = "Dẫn động cầu sau (RWD)";
                        c.Dimensions = "4.751 × 1.820 × 1.437 mm";
                        c.Wheelbase = "2.865 mm";
                        c.GroundClearance = "135 mm";
                        c.FuelConsumption = "6,8 L/100km (hỗn hợp)";
                        c.SafetyFeatures = "7 túi khí, Active Brake Assist, ATTENTION ASSIST, Camera lùi";
                        c.ImageUrl ??= "https://images.unsplash.com/photo-1618843479313-40f8afb4b4d8?auto=format&fit=crop&w=900&q=80";
                    }
                    carsChanged = true;
                }
            }
            if (carsChanged) db.SaveChanges();
        }

        // 3. Seed Accessories (với thông số kỹ thuật thật chi tiết như xe cộ)
        if (!db.Accessories.Any())
        {
            db.Accessories.AddRange(
                new Accessory
                {
                    Name = "Ghế Da Cao Cấp",
                    Category = "Nội thất",
                    Price = "15.000.000 ₫",
                    ImageUrl = "https://images.unsplash.com/photo-1503376780353-7e6692767b70?auto=format&fit=crop&w=800&q=80",
                    Brand = "AutoGarage Bespoke Leather",
                    Origin = "Ý (Nguyên liệu da bò Nappa)",
                    Description = "Bộ bọc ghế da bò Nappa Ý thật 100%, may thủ công chuẩn form từng dòng xe, tích hợp sưởi và làm mát.",
                    Material = "Da bò Nappa Ý thật 100%, đục lỗ thông hơi",
                    Dimensions = "May đo chuẩn form hàng ghế trước & sau theo từng dòng xe",
                    PowerOrCapacity = "Tích hợp sưởi 3 mức & quạt làm mát 12V",
                    Installation = "Bọc chuẩn form zin, giữ nguyên túi khí hông ghế",
                    Warranty = "24 tháng (bong tróc, nứt da)",
                    Features = "Thoáng khí, chống bám bẩn, đường chỉ đôi thể thao",
                    Compat = "Toyota Camry,Honda CR-V,Mazda CX-5,BMW 320i,Mercedes C200"
                },
                new Accessory
                {
                    Name = "Màn hình Android 12\"",
                    Category = "Nội thất",
                    Price = "8.500.000 ₫",
                    ImageUrl = "https://images.unsplash.com/photo-1549399542-7e3f8b79c341?auto=format&fit=crop&w=800&q=80",
                    Brand = "Zestech / OLEDPro",
                    Origin = "Trung Quốc (Công nghệ Nhật Bản)",
                    Description = "Màn hình Android 12.3 inch QLED sắc nét, chip xử lý 8 nhân mạnh mẽ, tích hợp Apple CarPlay/Android Auto không dây.",
                    Material = "Kính cường lực 2.5D QLED chống chói",
                    Dimensions = "12.3 inch — Độ phân giải Full HD 1920 × 720 px",
                    PowerOrCapacity = "CPU 8 nhân 2.0GHz, RAM 4GB / ROM 64GB, Android 12, 4G LTE",
                    Installation = "Cắm giắc zin 100% (Plug & Play), kèm mặt dưỡng theo xe",
                    Warranty = "24 tháng (1 đổi 1 trong 12 tháng)",
                    Features = "Apple CarPlay / Android Auto không dây, DSP 32 kênh, ra lệnh giọng nói tiếng Việt, Vietmap",
                    Compat = "Toyota Camry,Honda CR-V,Ford Ranger,Mazda CX-5"
                },
                new Accessory
                {
                    Name = "Thảm Lót Sàn 5D",
                    Category = "Nội thất",
                    Price = "2.200.000 ₫",
                    ImageUrl = "https://images.unsplash.com/photo-1486262715619-67b85e0b08d3?auto=format&fit=crop&w=800&q=80",
                    Brand = "KATA / AutoGarage Pro",
                    Origin = "Việt Nam / Thái Lan",
                    Description = "Thảm da lót sàn 5D cắt CNC 3D vừa khít 100% sàn xe, chống thấm nước và cách âm gầm hiệu quả.",
                    Material = "Da PU Carbon 5 lớp kết hợp lớp xốp XPE chống ồn",
                    Dimensions = "Cắt CNC 3D chuẩn kích thước sàn xe từng đời",
                    PowerOrCapacity = "Độ dày 12 mm — Chịu nhiệt -20°C đến 80°C",
                    Installation = "Khóa cài cố định chống xô lệch, lắp đặt trong 10 phút",
                    Warranty = "12 tháng",
                    Features = "Chống thấm nước 100%, không mùi độc hại, cách âm gầm, dễ vệ sinh",
                    Compat = "Toyota Camry,Honda CR-V,Mazda CX-5,Ford Ranger,Hyundai"
                },
                new Accessory
                {
                    Name = "Cánh Gió Thể Thao",
                    Category = "Ngoại thất",
                    Price = "5.500.000 ₫",
                    ImageUrl = "https://images.unsplash.com/photo-1544829099-b9a0c07fad1a?auto=format&fit=crop&w=800&q=80",
                    Brand = "AutoGarage Aero",
                    Origin = "Đài Loan",
                    Description = "Cánh gió sợi Carbon Fiber 3K tăng tính khí động học, ổn định thân xe ở tốc độ cao và nâng tầm diện mạo.",
                    Material = "Sợi Carbon Fiber 3K phủ bóng chống tia UV",
                    Dimensions = "1.380 × 165 × 55 mm (Trọng lượng ~1,4 kg)",
                    PowerOrCapacity = "Tăng lực ép khí động học xuống trục sau ở tốc độ > 100 km/h",
                    Installation = "Cố định bằng keo 3M VHB chính hãng + ốc định vị (tùy mẫu xe)",
                    Warranty = "12 tháng",
                    Features = "Kháng tia UV không ố vàng, giảm lực cản gió, tăng vẻ thể thao",
                    Compat = "Honda CR-V,Mazda CX-5,BMW 320i,Ford Ranger"
                },
                new Accessory
                {
                    Name = "Camera 360 Độ",
                    Category = "An toàn",
                    Price = "7.800.000 ₫",
                    ImageUrl = "https://images.unsplash.com/photo-1580273916550-e323be2ae537?auto=format&fit=crop&w=800&q=80",
                    Brand = "Owin / Elliview V5",
                    Origin = "Hàn Quốc / Trung Quốc",
                    Description = "Hệ thống Camera 360 độ 4 mắt Sony 1080P hiển thị toàn cảnh 3D xung quanh xe, xóa điểm mù khi lùi và vào hẻm.",
                    Material = "Vỏ hợp kim nhôm chống va đập, thấu kính thủy tinh 6 lớp",
                    Dimensions = "4 mắt camera Sony IMX225 AHD 1080P (góc rộng 180°/mắt)",
                    PowerOrCapacity = "Nguồn 12V, chuẩn kháng nước & bụi IP68, lưu hành trình 4 hướng",
                    Installation = "Lắp tại gương chiếu hậu, mặt ca-lăng & cốp sau, cắm giắc zin CANBUS",
                    Warranty = "18 tháng",
                    Features = "Giả lập 3D toàn cảnh, xóa điểm mù, đánh lái theo vô-lăng, tự bật khi đi chậm < 20 km/h",
                    Compat = "Toyota Camry,Honda CR-V,Ford Ranger,Mazda CX-5,BMW 320i,Mercedes C200"
                },
                new Accessory
                {
                    Name = "Lốp Michelin Pilot Sport",
                    Category = "Vận hành",
                    Price = "4.200.000 ₫",
                    ImageUrl = "https://images.unsplash.com/photo-1578844251758-2f71da64c96f?auto=format&fit=crop&w=800&q=80",
                    Brand = "Michelin",
                    Origin = "Thái Lan / Pháp",
                    Description = "Lốp hiệu suất cao Michelin Pilot Sport 5 bám đường ướt/khô xuất sắc, vận hành êm ái và tuổi thọ gai lốp dài.",
                    Material = "Hợp chất cao su Dual Sport Tread (silica + elastomer)",
                    Dimensions = "235/45ZR18 (98Y) XL — Bề rộng 235 mm, mâm 18 inch",
                    PowerOrCapacity = "Chỉ số tải trọng 98 (750 kg/lốp), tốc độ tối đa Y (300 km/h)",
                    Installation = "Thay thế, cân bằng động & bơm khí Nitơ tiêu chuẩn",
                    Warranty = "60 tháng (theo tiêu chuẩn Michelin Việt Nam)",
                    Features = "Bám đường ướt/khô hạng A, công nghệ MaxTouch tăng tuổi thọ gai lốp, thành lốp nhung Premium Touch",
                    Compat = "Toyota Camry,BMW 320i,Mercedes C200"
                },
                new Accessory
                {
                    Name = "Ắc Quy Khô 12V",
                    Category = "Vận hành",
                    Price = "2.900.000 ₫",
                    ImageUrl = "https://images.unsplash.com/photo-1619642751034-765dfdf7c58e?auto=format&fit=crop&w=800&q=80",
                    Brand = "Varta / GS Battery",
                    Origin = "Hàn Quốc / Việt Nam",
                    Description = "Ắc quy khô miễn bảo dưỡng 12V 70Ah dòng khởi động lạnh mạnh mẽ, tuổi thọ cao và ổn định cho xe hiện đại.",
                    Material = "Vỏ nhựa PP chịu nhiệt, bản cực hợp kim Chì - Canxi (MF)",
                    Dimensions = "260 × 173 × 225 mm (Chuẩn cọc D26L / DIN70)",
                    PowerOrCapacity = "Điện áp 12V — Dung lượng 70Ah — Dòng khởi động lạnh CCA 650A",
                    Installation = "Ắc quy khô miễn bảo dưỡng, lắp đặt & kiểm tra máy phát miễn phí",
                    Warranty = "24 tháng",
                    Features = "Khởi động mạnh tức thì, chống rò rỉ axit, mắt thần kiểm tra tình trạng bình",
                    Compat = "Toyota Camry,Honda CR-V,Ford Ranger,Mazda CX-5,BMW 320i,Mercedes C200"
                },
                new Accessory
                {
                    Name = "Vô Lăng Bọc Da",
                    Category = "Nội thất",
                    Price = "1.800.000 ₫",
                    ImageUrl = "https://images.unsplash.com/photo-1511919884226-fd3cad34687c?auto=format&fit=crop&w=800&q=80",
                    Brand = "Sparco / AutoGarage Craft",
                    Origin = "Ý / Đài Loan",
                    Description = "Bọc vô lăng da Nappa may thủ công chống trượt, thấm hút mồ hôi tay và bảo vệ vô lăng nguyên bản.",
                    Material = "Da PU Nappa cao cấp kết hợp lõi cao su tự nhiên không mùi",
                    Dimensions = "Đường kính 37 - 38 cm (Size M tiêu chuẩn ô tô 4–7 chỗ)",
                    PowerOrCapacity = "Độ dày vành 34 mm, độ bám tay tăng 40%",
                    Installation = "Ôm khít vô lăng nguyên bản, lắp đặt nhanh trong 2 phút",
                    Warranty = "6 tháng",
                    Features = "Thoáng khí chống mồ hôi tay, chống trượt khi đánh lái gắt, bảo vệ vô lăng zin",
                    Compat = "Toyota Camry,Honda CR-V,Mazda CX-5,Ford Ranger,Hyundai"
                }
            );
            db.SaveChanges();
        }
        else
        {
            // Xóa các emoji cũ & tự động bổ sung thông số thật cho các phụ kiện đã có trong DB
            var existingAccs = db.Accessories.ToList();
            bool accChanged = false;
            foreach (var a in existingAccs)
            {
                if (a.ImageUrl != null && !a.ImageUrl.StartsWith("/") && !a.ImageUrl.StartsWith("http") && !a.ImageUrl.StartsWith("data:image/"))
                {
                    a.ImageUrl = null;
                    accChanged = true;
                }

                if (string.IsNullOrWhiteSpace(a.Brand))
                {
                    var lower = a.Name.ToLower();
                    if (lower.Contains("ghế da"))
                    {
                        a.Brand = "AutoGarage Bespoke Leather";
                        a.Origin = "Ý (Nguyên liệu da bò Nappa)";
                        a.Material = "Da bò Nappa Ý thật 100%, đục lỗ thông hơi";
                        a.Dimensions = "May đo chuẩn form hàng ghế trước & sau theo từng dòng xe";
                        a.PowerOrCapacity = "Tích hợp sưởi 3 mức & quạt làm mát 12V";
                        a.Installation = "Bọc chuẩn form zin, giữ nguyên túi khí hông ghế";
                        a.Warranty = "24 tháng (bong tróc, nứt da)";
                        a.Features = "Thoáng khí, chống bám bẩn, đường chỉ đôi thể thao";
                        a.ImageUrl ??= "https://images.unsplash.com/photo-1503376780353-7e6692767b70?auto=format&fit=crop&w=800&q=80";
                    }
                    else if (lower.Contains("màn hình"))
                    {
                        a.Brand = "Zestech / OLEDPro";
                        a.Origin = "Trung Quốc (Công nghệ Nhật Bản)";
                        a.Material = "Kính cường lực 2.5D QLED chống chói";
                        a.Dimensions = "12.3 inch — Độ phân giải Full HD 1920 × 720 px";
                        a.PowerOrCapacity = "CPU 8 nhân 2.0GHz, RAM 4GB / ROM 64GB, Android 12, 4G LTE";
                        a.Installation = "Cắm giắc zin 100% (Plug & Play), kèm mặt dưỡng theo xe";
                        a.Warranty = "24 tháng (1 đổi 1 trong 12 tháng)";
                        a.Features = "Apple CarPlay / Android Auto không dây, DSP 32 kênh, ra lệnh giọng nói tiếng Việt, Vietmap";
                        a.ImageUrl ??= "https://images.unsplash.com/photo-1549399542-7e3f8b79c341?auto=format&fit=crop&w=800&q=80";
                    }
                    else if (lower.Contains("thảm"))
                    {
                        a.Brand = "KATA / AutoGarage Pro";
                        a.Origin = "Việt Nam / Thái Lan";
                        a.Material = "Da PU Carbon 5 lớp kết hợp lớp xốp XPE chống ồn";
                        a.Dimensions = "Cắt CNC 3D chuẩn kích thước sàn xe từng đời";
                        a.PowerOrCapacity = "Độ dày 12 mm — Chịu nhiệt -20°C đến 80°C";
                        a.Installation = "Khóa cài cố định chống xô lệch, lắp đặt trong 10 phút";
                        a.Warranty = "12 tháng";
                        a.Features = "Chống thấm nước 100%, không mùi độc hại, cách âm gầm, dễ vệ sinh";
                        a.ImageUrl ??= "https://images.unsplash.com/photo-1486262715619-67b85e0b08d3?auto=format&fit=crop&w=800&q=80";
                    }
                    else if (lower.Contains("cánh gió"))
                    {
                        a.Brand = "AutoGarage Aero";
                        a.Origin = "Đài Loan";
                        a.Material = "Sợi Carbon Fiber 3K phủ bóng chống tia UV";
                        a.Dimensions = "1.380 × 165 × 55 mm (Trọng lượng ~1,4 kg)";
                        a.PowerOrCapacity = "Tăng lực ép khí động học xuống trục sau ở tốc độ > 100 km/h";
                        a.Installation = "Cố định bằng keo 3M VHB chính hãng + ốc định vị (tùy mẫu xe)";
                        a.Warranty = "12 tháng";
                        a.Features = "Kháng tia UV không ố vàng, giảm lực cản gió, tăng vẻ thể thao";
                        a.ImageUrl ??= "https://images.unsplash.com/photo-1544829099-b9a0c07fad1a?auto=format&fit=crop&w=800&q=80";
                    }
                    else if (lower.Contains("camera"))
                    {
                        a.Brand = "Owin / Elliview V5";
                        a.Origin = "Hàn Quốc / Trung Quốc";
                        a.Material = "Vỏ hợp kim nhôm chống va đập, thấu kính thủy tinh 6 lớp";
                        a.Dimensions = "4 mắt camera Sony IMX225 AHD 1080P (góc rộng 180°/mắt)";
                        a.PowerOrCapacity = "Nguồn 12V, chuẩn kháng nước & bụi IP68, lưu hành trình 4 hướng";
                        a.Installation = "Lắp tại gương chiếu hậu, mặt ca-lăng & cốp sau, cắm giắc zin CANBUS";
                        a.Warranty = "18 tháng";
                        a.Features = "Giả lập 3D toàn cảnh, xóa điểm mù, đánh lái theo vô-lăng, tự bật khi đi chậm < 20 km/h";
                        a.ImageUrl ??= "https://images.unsplash.com/photo-1580273916550-e323be2ae537?auto=format&fit=crop&w=800&q=80";
                    }
                    else if (lower.Contains("lốp") || lower.Contains("michelin"))
                    {
                        a.Brand = "Michelin";
                        a.Origin = "Thái Lan / Pháp";
                        a.Material = "Hợp chất cao su Dual Sport Tread (silica + elastomer)";
                        a.Dimensions = "235/45ZR18 (98Y) XL — Bề rộng 235 mm, mâm 18 inch";
                        a.PowerOrCapacity = "Chỉ số tải trọng 98 (750 kg/lốp), tốc độ tối đa Y (300 km/h)";
                        a.Installation = "Thay thế, cân bằng động & bơm khí Nitơ tiêu chuẩn";
                        a.Warranty = "60 tháng (theo tiêu chuẩn Michelin Việt Nam)";
                        a.Features = "Bám đường ướt/khô hạng A, công nghệ MaxTouch tăng tuổi thọ gai lốp, thành lốp nhung Premium Touch";
                        a.ImageUrl ??= "https://images.unsplash.com/photo-1578844251758-2f71da64c96f?auto=format&fit=crop&w=800&q=80";
                    }
                    else if (lower.Contains("ắc quy"))
                    {
                        a.Brand = "Varta / GS Battery";
                        a.Origin = "Hàn Quốc / Việt Nam";
                        a.Material = "Vỏ nhựa PP chịu nhiệt, bản cực hợp kim Chì - Canxi (MF)";
                        a.Dimensions = "260 × 173 × 225 mm (Chuẩn cọc D26L / DIN70)";
                        a.PowerOrCapacity = "Điện áp 12V — Dung lượng 70Ah — Dòng khởi động lạnh CCA 650A";
                        a.Installation = "Ắc quy khô miễn bảo dưỡng, lắp đặt & kiểm tra máy phát miễn phí";
                        a.Warranty = "24 tháng";
                        a.Features = "Khởi động mạnh tức thì, chống rò rỉ axit, mắt thần kiểm tra tình trạng bình";
                        a.ImageUrl ??= "https://images.unsplash.com/photo-1619642751034-765dfdf7c58e?auto=format&fit=crop&w=800&q=80";
                    }
                    else
                    {
                        a.Brand = "Sparco / AutoGarage Craft";
                        a.Origin = "Ý / Đài Loan";
                        a.Material = "Da PU Nappa cao cấp kết hợp lõi cao su tự nhiên không mùi";
                        a.Dimensions = "Đường kính 37 - 38 cm (Size M tiêu chuẩn ô tô 4–7 chỗ)";
                        a.PowerOrCapacity = "Độ dày vành 34 mm, độ bám tay tăng 40%";
                        a.Installation = "Ôm khít vô lăng nguyên bản, lắp đặt nhanh trong 2 phút";
                        a.Warranty = "6 tháng";
                        a.Features = "Thoáng khí chống mồ hôi tay, chống trượt khi đánh lái gắt, bảo vệ vô lăng zin";
                        a.ImageUrl ??= "https://images.unsplash.com/photo-1511919884226-fd3cad34687c?auto=format&fit=crop&w=800&q=80";
                    }
                    accChanged = true;
                }
            }
            if (accChanged) db.SaveChanges();
        }

        // 4. Seed Notifications
        if (!db.Notifications.Any())
        {
            db.Notifications.AddRange(
                new Notification
                {
                    Title = "Bảo dưỡng định kỳ",
                    Content = "Ưu đãi 20% gói bảo dưỡng định kỳ cho khách hàng mới trong tháng này.",
                    Date = DateTime.UtcNow
                },
                new Notification
                {
                    Title = "Khuyến mãi lốp xe",
                    Content = "Mua 3 tặng 1 cho dòng lốp Michelin Pilot Sport từ ngày 1/11 đến 30/11.",
                    Date = DateTime.UtcNow.AddDays(-2)
                }
            );
            db.SaveChanges();
        }

        // 5. Seed Events
        if (!db.Events.Any())
        {
            db.Events.AddRange(
                new Event
                {
                    Name = "Flash Sale Phụ Kiện",
                    Code = "SALE30",
                    EndDate = DateTime.UtcNow.AddDays(7),
                    Status = "Đang diễn ra"
                },
                new Event
                {
                    Name = "Chào Bạn Mới",
                    Code = "WELCOME10",
                    EndDate = DateTime.UtcNow.AddDays(30),
                    Status = "Đang diễn ra"
                },
                new Event
                {
                    Name = "Miễn Phí Vận Chuyển",
                    Code = "SHIPFREE",
                    EndDate = DateTime.UtcNow.AddDays(14),
                    Status = "Đang diễn ra"
                }
            );
            db.SaveChanges();
        }

        // 6. Seed Chat
        if (!db.ChatMessages.Any())
        {
            var adminUser = db.Users.FirstOrDefault(u => u.Role == "admin");
            var custUser = db.Users.FirstOrDefault(u => u.Role == "customer");
            db.ChatMessages.AddRange(
                new ChatMessage
                {
                    UserId = custUser?.Id,
                    From = "customer",
                    Sender = "Khách Hàng (Demo)",
                    SenderEmail = "khachhang@autogarage.vn",
                    Text = "Xin chào, tôi cần tư vấn về xe Toyota Camry!",
                    Time = DateTime.UtcNow.AddMinutes(-10)
                },
                new ChatMessage
                {
                    UserId = adminUser?.Id,
                    From = "admin",
                    Sender = "AutoGarage Admin",
                    SenderEmail = "admin@autogarage.vn",
                    Text = "Chào bạn, Toyota Camry hiện đang có sẵn xe giao ngay. Bạn cần tư vấn về giá hay thủ tục trả góp?",
                    Time = DateTime.UtcNow.AddMinutes(-5)
                }
            );
            db.SaveChanges();
        }

        // 7. Seed News
        if (!db.News.Any())
        {
            var adminUser = db.Users.FirstOrDefault(u => u.Role == "admin");
            db.News.AddRange(
                new News
                {
                    Title = "Đánh Giá Toyota Camry 2024: Đẳng Cấp Sedan Hạng D Trở Lại",
                    Category = "Xe Mới",
                    Summary = "Toyota Camry 2024 mang diện mạo hoàn toàn mới với thiết kế thể thao, hệ truyền động Hybrid tiết kiệm nhiên liệu vượt trội và gói an toàn TSS 3.0.",
                    Content = @"<p>Toyota Camry 2024 thế hệ mới chính thức ra mắt với nhiều cải tiến đột phá từ ngoại thất, nội thất đến hệ truyền động. Chiếc sedan hạng D huyền thoại này tiếp tục khẳng định vị thế dẫn đầu phân khúc tại thị trường Việt Nam.</p>
<h4>1. Thiết Kế Ngoại Thất Hiện Đại</h4>
<p>Lấy cảm hứng từ ngôn ngữ thiết kế Hammerhead mới của Toyota, Camry 2024 sở hữu cụm đèn định vị ban ngày hình chữ C sắc sảo, lưới tản nhiệt mở rộng và đường gân dập nổi thể thao vuốt dài dọc thân xe. Mâm xe 19 inch đa chấu tạo điểm nhấn khỏe khoắn và sang trọng.</p>
<h4>2. Nội Thất Tiện Nghi Và Công Nghệ Vượt Trội</h4>
<p>Khoang lái được tái thiết kế hoàn toàn với cụm đồng hồ kỹ thuật số 12.3 inch, màn hình giải trí trung tâm 12.3 inch hỗ trợ kết nối Apple CarPlay và Android Auto không dây. Hệ thống âm thanh vòm JBL 9 loa mang lại trải nghiệm âm thanh sống động.</p>
<h4>3. Động Cơ Hybrid Tiết Kiệm Nhiên Liệu</h4>
<p>Phiên bản Hybrid thế hệ thứ 5 kết hợp động cơ 2.5L 4 xi-lanh cùng mô-tơ điện sản sinh công suất tổng hợp lên đến 225 mã lực, mức tiêu thụ nhiên liệu chỉ khoảng 4.5L/100km trên đường hỗn hợp.</p>
<h4>4. Gói An Toàn Chủ Động Toyota Safety Sense 3.0</h4>
<p>Hệ thống cảnh báo tiền va chạm, kiểm soát hành trình chủ động radar ở mọi dải tốc độ, hỗ trợ giữ làn đường và cảnh báo điểm mù mang lại sự an tâm tuyệt đối cho người lái.</p>",
                    ImageUrl = "https://images.unsplash.com/photo-1621007947382-bb3c3994e3fb?auto=format&fit=crop&w=800&q=80",
                    AuthorId = adminUser?.Id,
                    Views = 152,
                    CreatedAt = DateTime.UtcNow.AddDays(-2)
                },
                new News
                {
                    Title = "5 Phụ Kiện Ô Tô Không Thể Thiếu Khi Mua Xe Mới",
                    Category = "Kinh Nghiệm",
                    Summary = "Từ camera 360 độ, màn hình Android đến thảm lót sàn 5D — điểm danh những trang bị giúp xế cưng tiện nghi, sang trọng và an toàn tối đa.",
                    Content = @"<p>Sau khi nhận chiếc xe mới tinh từ showroom, việc trang bị thêm những phụ kiện cần thiết không chỉ giúp xe thêm tiện nghi mà còn bảo vệ nội ngoại thất và nâng cao độ an toàn cho cả gia đình.</p>
<h4>1. Camera Hành Trình & Camera 360 Độ</h4>
<p>Đây là trang bị quan trọng hàng đầu giúp ghi lại toàn bộ hành trình, cung cấp bằng chứng khách quan khi xảy ra va chạm và hỗ trợ đỗ xe dễ dàng trong các không gian hẹp.</p>
<h4>2. Phim Cách Nhiệt Cao Cấp</h4>
<p>Với khí hậu nhiệt đới nắng nóng tại Việt Nam, dán phim cách nhiệt giúp cản tia cực tím UV đến 99%, giảm nhiệt độ cabin xe, bảo vệ da và các chi tiết nội thất nhựa, da khỏi lão hóa.</p>
<h4>3. Thảm Lót Sàn Ô Tô Tràn Viền</h4>
<p>Thảm lót sàn giữ cho sàn nỉ nguyên bản luôn sạch sẽ, ngăn nước, bụi bẩn và dễ dàng tháo rời vệ sinh nhanh chóng.</p>
<h4>4. Cảm Biến Áp Suất Lốp (TPMS)</h4>
<p>Theo dõi liên tục áp suất và nhiệt độ của từng bánh xe, cảnh báo sớm nguy cơ xì lốp hoặc nổ lốp khi di chuyển trên cao tốc.</p>
<h4>5. Bơm Lốp Điện Tử Cầm Tay & Kích Bình</h4>
<p>Bộ cứu hộ mini giúp bạn tự tin xử lý sự cố bất ngờ trên đường xa mà không cần phụ thuộc vào xe cứu hộ.</p>",
                    ImageUrl = "https://images.unsplash.com/photo-1486006920555-c77dce18193b?auto=format&fit=crop&w=800&q=80",
                    AuthorId = adminUser?.Id,
                    Views = 240,
                    CreatedAt = DateTime.UtcNow.AddDays(-5)
                },
                new News
                {
                    Title = "Xu Hướng Xe Hybrid Và Xe Điện Tại Thị Trường Việt Nam 2024",
                    Category = "Công Nghệ",
                    Summary = "Hạ tầng trạm sạc cùng chính sách ưu đãi thuế đang mở ra kỷ nguyên mới cho các dòng xe điện và Hybrid bảo vệ môi trường tại Việt Nam.",
                    Content = @"<p>Năm 2024 đánh dấu bước chuyển mình mạnh mẽ của thị trường ô tô Việt Nam khi các dòng xe điện (EV) và xe lai Hybrid (HEV/PHEV) ngày càng được người tiêu dùng đón nhận nồng nhiệt.</p>
<h4>1. Ưu Thế Vượt Trội Về Chi Phí Vận Hành</h4>
<p>Giá xăng dầu biến động cùng công nghệ pin thế hệ mới giúp chi phí vận hành mỗi km của xe điện và Hybrid thấp hơn từ 40% đến 60% so với xe thuần động cơ đốt trong truyền thống.</p>
<h4>2. Chính Sách Khuyến Khích Từ Chính Phủ</h4>
<p>Chính sách miễn lệ phí trước bạ cho ô tô điện cùng các ưu đãi thuế tiêu thụ đặc biệt đã tạo cú hích lớn giúp người tiêu dùng dễ dàng tiếp cận công nghệ xanh.</p>
<h4>3. Hạ Tầng Trạm Sạc Mở Rộng Thần Tốc</h4>
<p>Mạng lưới trạm sạc công cộng phủ khắp các trạm dừng nghỉ cao tốc, trung tâm thương mại và tòa nhà văn phòng giải tỏa nỗi lo hết pin trên các chặng đường dài.</p>",
                    ImageUrl = "https://images.unsplash.com/photo-1593941707882-a5bba14938c7?auto=format&fit=crop&w=800&q=80",
                    AuthorId = adminUser?.Id,
                    Views = 310,
                    CreatedAt = DateTime.UtcNow.AddDays(-8)
                }
            );
            db.SaveChanges();
        }

        // 5. Seed Dữ liệu mẫu Lịch sử bảo dưỡng / sửa chữa (để test tra cứu VIN & Biển số)
        if (!db.ServiceHistoryRecords.Any())
        {
            db.ServiceHistoryRecords.AddRange(
                new ServiceHistoryRecord
                {
                    LicensePlate = "51H-888.88",
                    VinNumber = "VNTOYOTA202401",
                    CarModel = "Toyota Camry 2.5Q",
                    CustomerName = "Nguyễn Văn Khách",
                    PhoneNumber = "0901234567",
                    ServiceDate = DateTime.Now.AddMonths(-3),
                    MileageKm = 10000,
                    ServicePerformed = "Bảo dưỡng cấp 2 (10.000 Km), Thay dầu tổng hợp cao cấp, Lọc dầu, Vệ sinh thắng 4 bánh",
                    PartsReplaced = "Nhớt động cơ Fully Synthetic 5W-30, Lọc nhớt chính hãng, Nước rửa kính Wurth",
                    TotalCost = 1850000,
                    TechnicianName = "KTV Trần Văn Hùng",
                    NextServiceRecommendation = "Bảo dưỡng 15.000 Km hoặc sau 3 tháng tới",
                    CreatedAt = DateTime.Now.AddMonths(-3)
                },
                new ServiceHistoryRecord
                {
                    LicensePlate = "51H-888.88",
                    VinNumber = "VNTOYOTA202401",
                    CarModel = "Toyota Camry 2.5Q",
                    CustomerName = "Nguyễn Văn Khách",
                    PhoneNumber = "0901234567",
                    ServiceDate = DateTime.Now.AddDays(-20),
                    MileageKm = 15200,
                    ServicePerformed = "Bảo dưỡng định kỳ 15.000 Km, Kiểm tra hệ thống phanh, Cân bằng động 4 lốp",
                    PartsReplaced = "Dung dịch súc béc xăng, Lọc gió động cơ",
                    TotalCost = 1200000,
                    TechnicianName = "KTV Lê Minh Tuấn",
                    NextServiceRecommendation = "Bảo dưỡng 20.000 Km (Cấp lớn)",
                    CreatedAt = DateTime.Now.AddDays(-20)
                },
                new ServiceHistoryRecord
                {
                    LicensePlate = "30G-678.99",
                    VinNumber = "VNFORD2024RNG",
                    CarModel = "Ford Ranger Wildtrak",
                    CustomerName = "Lê Hoàng Nam",
                    PhoneNumber = "0912345678",
                    ServiceDate = DateTime.Now.AddMonths(-1),
                    MileageKm = 20000,
                    ServicePerformed = "Bảo dưỡng cấp 3 (20.000 Km), Thay nhớt máy, Thay lọc dầu, Kiểm tra hệ dẫn động 4x4",
                    PartsReplaced = "Nhớt động cơ Diesel Castrol 5W-30, Lọc nhiên liệu, Lọc gió cabin than hoạt tính",
                    TotalCost = 2850000,
                    TechnicianName = "KTV Phạm Văn Đức",
                    NextServiceRecommendation = "Bảo dưỡng 25.000 Km",
                    CreatedAt = DateTime.Now.AddMonths(-1)
                }
            );
            db.SaveChanges();
        }

        // 6. Seed Mẫu Khách hàng tiềm năng (Customer Leads)
        if (!db.CustomerLeads.Any())
        {
            db.CustomerLeads.AddRange(
                new CustomerLead
                {
                    FullName = "Nguyễn Văn Khách",
                    PhoneNumber = "0901234567",
                    Email = "khachhang@autogarage.vn",
                    LeadSource = "Lái thử",
                    InterestedCarOrService = "Toyota Camry 2024",
                    AssignedConsultant = "Nguyễn Văn Tuấn (Sales)",
                    Stage = "Đang liên hệ",
                    Notes = "Khách quan tâm gói trả góp 80% trong 5 năm, dự kiến lấy xe trong tháng.",
                    ExpectedValue = 1150000000,
                    CreatedAt = DateTime.Now.AddDays(-2)
                },
                new CustomerLead
                {
                    FullName = "Trần Thị Mai",
                    PhoneNumber = "0987654321",
                    Email = "maitt@gmail.com",
                    LeadSource = "Báo giá lăn bánh",
                    InterestedCarOrService = "Honda CR-V 2024",
                    AssignedConsultant = "Trần Thu Hà (Sales)",
                    Stage = "Hẹn xem xe",
                    Notes = "Hẹn đến showroom lái thử và xem nội thất màu nâu vào thứ Bảy.",
                    ExpectedValue = 1050000000,
                    CreatedAt = DateTime.Now.AddDays(-1)
                }
            );
            db.SaveChanges();
        }

        // 8. Seed Dealers / Showrooms
        if (!db.Dealers.Any())
        {
            db.Dealers.AddRange(
                new Dealer
                {
                    Name = "AutoGarage Flagship Quận 1",
                    City = "TP. Hồ Chí Minh",
                    Address = "128 Nguyễn Huệ, P. Bến Nghé, Quận 1, TP. Hồ Chí Minh",
                    Phone = "028 3822 8899",
                    WorkingHours = "08:00 - 19:00 (Thứ 2 - Chủ Nhật)",
                    Latitude = 10.7745,
                    Longitude = 106.7037,
                    IsActive = true
                },
                new Dealer
                {
                    Name = "AutoGarage Trung Tâm Cầu Giấy",
                    City = "Hà Nội",
                    Address = "68 Trần Thái Tông, P. Dịch Vọng Hậu, Q. Cầu Giấy, Hà Nội",
                    Phone = "024 3795 6688",
                    WorkingHours = "08:00 - 18:30 (Thứ 2 - Chủ Nhật)",
                    Latitude = 21.0313,
                    Longitude = 105.7885,
                    IsActive = true
                },
                new Dealer
                {
                    Name = "AutoGarage Miền Trung Hải Châu",
                    City = "Đà Nẵng",
                    Address = "215 Nguyễn Văn Linh, Q. Hải Châu, TP. Đà Nẵng",
                    Phone = "0236 365 7799",
                    WorkingHours = "08:00 - 18:00 (Thứ 2 - Thứ 7)",
                    Latitude = 16.0605,
                    Longitude = 108.2123,
                    IsActive = true
                }
            );
            db.SaveChanges();
        }

        // 9. Seed VehicleUnits (xe vật lý theo số khung VIN)
        if (!db.VehicleUnits.Any())
        {
            var firstDealer = db.Dealers.FirstOrDefault();
            var sampleCars = db.Cars.Take(4).ToList();
            int seq = 101;
            foreach (var c in sampleCars)
            {
                var prefix = string.IsNullOrWhiteSpace(c.VinPrefix) ? "AGVN2024" : c.VinPrefix.Trim().ToUpper();
                db.VehicleUnits.Add(new VehicleUnit
                {
                    CarId = c.Id,
                    DealerId = firstDealer?.Id,
                    VinNumber = $"{prefix}000{seq++}",
                    EngineNumber = $"ENG{seq}9981",
                    ExteriorColor = "Trắng Ngọc Trai",
                    InteriorColor = "Đen Da Cao Cấp",
                    Status = "Sẵn sàng giao",
                    ArrivalDate = DateTime.Now.AddDays(-7)
                });
                db.VehicleUnits.Add(new VehicleUnit
                {
                    CarId = c.Id,
                    DealerId = firstDealer?.Id,
                    VinNumber = $"{prefix}000{seq++}",
                    EngineNumber = $"ENG{seq}9982",
                    ExteriorColor = "Đen Ánh Kim",
                    InteriorColor = "Kem Nâu Sang Trọng",
                    Status = "Sẵn sàng giao",
                    ArrivalDate = DateTime.Now.AddDays(-3)
                });
            }
            db.SaveChanges();
        }
    }
}
