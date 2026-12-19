using AutoGarageMVC.Models;
using AutoGarageMVC.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddMemoryCache();
builder.Services.AddControllersWithViews(opt =>
{
    opt.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute());
});

builder.Services.AddDbContext<AutoGarageDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("Default"), sql =>
    {
        sql.CommandTimeout(90);
        sql.EnableRetryOnFailure(3);
    }));

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(opt =>
{
    opt.IdleTimeout = TimeSpan.FromHours(2);
    opt.Cookie.HttpOnly = true;
    opt.Cookie.IsEssential = true;
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<PasswordHasher>();
builder.Services.AddScoped<ImageUploadService>();
builder.Services.AddScoped<ExcelImportService>();
builder.Services.AddScoped<EmailSmsService>();

builder.Services.AddAuthentication("AutoGarageCookie")
    .AddCookie("AutoGarageCookie", opt =>
    {
        opt.LoginPath = "/Auth/Login";
        opt.AccessDeniedPath = "/Auth/Login";
        opt.ExpireTimeSpan = TimeSpan.FromDays(7);
    });

builder.Services.AddAuthorization();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});

var app = builder.Build();

// Migrate / Ensure database and seed data
try
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AutoGarageDbContext>();
    db.Database.EnsureCreated();

    // Tự động nâng cấp schema theo từng lệnh độc lập để tránh lỗi biên dịch batch SQL Server
    void ExecSql(string sql)
    {
        try { db.Database.ExecuteSqlRaw(sql); }
        catch (Exception sqlEx) { app.Logger.LogWarning(sqlEx, "Schema step skipped/warning: {Sql}", sql.Length > 120 ? sql[..120] : sql); }
    }

    // 1. Tạo các bảng nếu chưa tồn tại (bao gồm cả DB cũ thiếu bảng)
    ExecSql(@"
        IF OBJECT_ID('News', 'U') IS NULL
        BEGIN
            CREATE TABLE News (
                Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                Title NVARCHAR(300) NOT NULL,
                Summary NVARCHAR(MAX) NOT NULL,
                Content NVARCHAR(MAX) NOT NULL,
                ImageUrl NVARCHAR(MAX) NULL,
                Category NVARCHAR(100) NOT NULL DEFAULT N'Tin tức',
                AuthorId INT NULL FOREIGN KEY REFERENCES Users(Id) ON DELETE SET NULL,
                Views INT NOT NULL DEFAULT 0,
                CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
                UpdatedAt DATETIME2 NULL
            );
        END");

    ExecSql(@"
        IF OBJECT_ID('TestDriveBookings', 'U') IS NULL
        BEGIN
            CREATE TABLE TestDriveBookings (
                Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                CarId INT NULL FOREIGN KEY REFERENCES Cars(Id) ON DELETE SET NULL,
                UserId INT NULL FOREIGN KEY REFERENCES Users(Id) ON DELETE SET NULL,
                CustomerName NVARCHAR(200) NOT NULL,
                PhoneNumber NVARCHAR(50) NOT NULL,
                Email NVARCHAR(200) NULL,
                CarModelName NVARCHAR(200) NOT NULL,
                PreferredDate DATETIME2 NOT NULL,
                PreferredTimeSlot NVARCHAR(100) NOT NULL DEFAULT N'Sáng (08:30 - 11:30)',
                LocationType NVARCHAR(100) NOT NULL DEFAULT N'Showroom',
                HomeAddress NVARCHAR(300) NULL,
                Note NVARCHAR(MAX) NULL,
                Status NVARCHAR(100) NOT NULL DEFAULT N'Chờ xác nhận',
                CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
            );
        END");

    ExecSql(@"
        IF OBJECT_ID('ServiceAppointments', 'U') IS NULL
        BEGIN
            CREATE TABLE ServiceAppointments (
                Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                UserId INT NULL FOREIGN KEY REFERENCES Users(Id) ON DELETE SET NULL,
                CustomerName NVARCHAR(200) NOT NULL,
                PhoneNumber NVARCHAR(50) NOT NULL,
                LicensePlate NVARCHAR(50) NOT NULL,
                CarBrandAndModel NVARCHAR(200) NOT NULL,
                ServicePackage NVARCHAR(200) NOT NULL,
                AppointmentDate DATETIME2 NOT NULL,
                TimeSlot NVARCHAR(100) NOT NULL DEFAULT N'08:30 - 10:00',
                CustomerNotes NVARCHAR(MAX) NULL,
                Status NVARCHAR(100) NOT NULL DEFAULT N'Chờ tiếp nhận',
                CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
            );
        END");

    ExecSql(@"
        IF OBJECT_ID('TradeInValuations', 'U') IS NULL
        BEGIN
            CREATE TABLE TradeInValuations (
                Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                UserId INT NULL FOREIGN KEY REFERENCES Users(Id) ON DELETE SET NULL,
                CustomerName NVARCHAR(200) NOT NULL,
                PhoneNumber NVARCHAR(50) NOT NULL,
                Email NVARCHAR(200) NULL,
                CurrentBrand NVARCHAR(100) NOT NULL,
                CurrentModel NVARCHAR(150) NOT NULL,
                ManufactureYear INT NOT NULL,
                Transmission NVARCHAR(100) NOT NULL DEFAULT N'Tự động',
                MileageKm INT NOT NULL DEFAULT 0,
                ImageUrl NVARCHAR(MAX) NULL,
                ConditionDescription NVARCHAR(MAX) NULL,
                TargetCarModel NVARCHAR(200) NULL,
                EstimatedPrice DECIMAL(18,2) NULL,
                Status NVARCHAR(100) NOT NULL DEFAULT N'Chờ thẩm định',
                AdminNote NVARCHAR(MAX) NULL,
                CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
            );
        END");

    ExecSql(@"
        IF OBJECT_ID('CarDepositBookings', 'U') IS NULL
        BEGIN
            CREATE TABLE CarDepositBookings (
                Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                DepositCode NVARCHAR(50) NOT NULL,
                CarId INT NULL FOREIGN KEY REFERENCES Cars(Id) ON DELETE SET NULL,
                UserId INT NULL FOREIGN KEY REFERENCES Users(Id) ON DELETE SET NULL,
                CustomerName NVARCHAR(200) NOT NULL,
                PhoneNumber NVARCHAR(50) NOT NULL,
                Email NVARCHAR(200) NULL,
                CarName NVARCHAR(200) NOT NULL,
                CarColor NVARCHAR(100) NULL,
                DepositAmount DECIMAL(18,2) NOT NULL DEFAULT 20000000,
                PaymentMethod NVARCHAR(50) NOT NULL DEFAULT 'QR_TRANSFER',
                PaymentStatus NVARCHAR(100) NOT NULL DEFAULT N'Chờ thanh toán',
                TransactionRef NVARCHAR(150) NULL,
                Note NVARCHAR(MAX) NULL,
                CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
            );
            CREATE UNIQUE INDEX IX_CarDepositBookings_DepositCode ON CarDepositBookings (DepositCode);
        END");

    ExecSql(@"
        IF OBJECT_ID('ServiceHistoryRecords', 'U') IS NULL
        BEGIN
            CREATE TABLE ServiceHistoryRecords (
                Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                UserId INT NULL FOREIGN KEY REFERENCES Users(Id) ON DELETE NO ACTION,
                ServiceAppointmentId INT NULL FOREIGN KEY REFERENCES ServiceAppointments(Id) ON DELETE SET NULL,
                LicensePlate NVARCHAR(50) NOT NULL,
                VinNumber NVARCHAR(100) NULL,
                CarModel NVARCHAR(200) NOT NULL,
                CustomerName NVARCHAR(200) NOT NULL,
                PhoneNumber NVARCHAR(50) NOT NULL,
                ServiceDate DATETIME2 NOT NULL DEFAULT GETDATE(),
                MileageKm INT NOT NULL DEFAULT 0,
                ServicePerformed NVARCHAR(MAX) NOT NULL,
                PartsReplaced NVARCHAR(MAX) NULL,
                TotalCost DECIMAL(18,2) NOT NULL DEFAULT 0,
                TechnicianName NVARCHAR(200) NOT NULL DEFAULT N'KTV AutoGarage',
                NextServiceRecommendation NVARCHAR(300) NULL,
                CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
            );
        END");

    ExecSql(@"
        IF OBJECT_ID('CustomerLeads', 'U') IS NULL
        BEGIN
            CREATE TABLE CustomerLeads (
                Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                UserId INT NULL FOREIGN KEY REFERENCES Users(Id) ON DELETE SET NULL,
                CarId INT NULL FOREIGN KEY REFERENCES Cars(Id) ON DELETE SET NULL,
                FullName NVARCHAR(200) NOT NULL,
                PhoneNumber NVARCHAR(50) NOT NULL,
                Email NVARCHAR(200) NULL,
                LeadSource NVARCHAR(100) NOT NULL DEFAULT N'Lái thử',
                InterestedCarOrService NVARCHAR(300) NOT NULL,
                AssignedConsultant NVARCHAR(200) NULL,
                Stage NVARCHAR(100) NOT NULL DEFAULT N'Mới tiếp nhận',
                Notes NVARCHAR(MAX) NULL,
                ExpectedValue DECIMAL(18,2) NULL,
                CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
                UpdatedAt DATETIME2 NULL
            );
        END");

    ExecSql(@"
        IF OBJECT_ID('ProductReviews', 'U') IS NULL
        BEGIN
            CREATE TABLE ProductReviews (
                Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                UserId INT NULL FOREIGN KEY REFERENCES Users(Id) ON DELETE SET NULL,
                ReviewerName NVARCHAR(200) NOT NULL,
                ItemType NVARCHAR(20) NOT NULL,
                ItemId INT NOT NULL,
                Rating INT NOT NULL DEFAULT 5,
                Comment NVARCHAR(MAX) NOT NULL,
                IsApproved BIT NOT NULL DEFAULT 1,
                CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
            );
            CREATE INDEX IX_ProductReviews_ItemType_ItemId ON ProductReviews (ItemType, ItemId);
        END");

    ExecSql(@"
        IF OBJECT_ID('WishlistItems', 'U') IS NULL
        BEGIN
            CREATE TABLE WishlistItems (
                Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                UserId INT NOT NULL FOREIGN KEY REFERENCES Users(Id) ON DELETE CASCADE,
                ItemType NVARCHAR(20) NOT NULL,
                ItemId INT NOT NULL,
                CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
            );
            CREATE UNIQUE INDEX IX_WishlistItems_User_Item ON WishlistItems (UserId, ItemType, ItemId);
        END");

    ExecSql(@"
        IF OBJECT_ID('Dealers', 'U') IS NULL
        BEGIN
            CREATE TABLE Dealers (
                Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                Name NVARCHAR(200) NOT NULL,
                City NVARCHAR(100) NOT NULL,
                Address NVARCHAR(300) NOT NULL,
                Phone NVARCHAR(50) NOT NULL,
                WorkingHours NVARCHAR(150) NOT NULL,
                Latitude FLOAT NOT NULL DEFAULT 10.7769,
                Longitude FLOAT NOT NULL DEFAULT 106.7009,
                IsActive BIT NOT NULL DEFAULT 1,
                CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
            );
        END");

    ExecSql(@"
        IF OBJECT_ID('VehicleUnits', 'U') IS NULL
        BEGIN
            CREATE TABLE VehicleUnits (
                Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                CarId INT NOT NULL FOREIGN KEY REFERENCES Cars(Id) ON DELETE CASCADE,
                DealerId INT NULL FOREIGN KEY REFERENCES Dealers(Id) ON DELETE SET NULL,
                CarDepositBookingId INT NULL FOREIGN KEY REFERENCES CarDepositBookings(Id) ON DELETE NO ACTION,
                VinNumber NVARCHAR(60) NOT NULL,
                EngineNumber NVARCHAR(60) NULL,
                ExteriorColor NVARCHAR(100) NOT NULL DEFAULT N'Trắng Ngọc Trai',
                InteriorColor NVARCHAR(100) NOT NULL DEFAULT N'Đen Da Cao Cấp',
                Status NVARCHAR(50) NOT NULL DEFAULT N'Sẵn sàng giao',
                Note NVARCHAR(300) NULL,
                ArrivalDate DATETIME2 NOT NULL DEFAULT GETDATE(),
                CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
            );
            CREATE UNIQUE INDEX IX_VehicleUnits_VinNumber ON VehicleUnits (VinNumber);
        END");

    ExecSql(@"
        IF OBJECT_ID('NotificationLogs', 'U') IS NULL
        BEGIN
            CREATE TABLE NotificationLogs (
                Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                Channel NVARCHAR(50) NOT NULL,
                Recipient NVARCHAR(200) NOT NULL,
                Subject NVARCHAR(300) NOT NULL,
                Message NVARCHAR(MAX) NOT NULL,
                Status NVARCHAR(100) NOT NULL,
                CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
            );
        END");

    // 2. Bổ sung từng cột còn thiếu (mỗi cột 1 lệnh riêng)
    var alterColumns = new[]
    {
        "IF COL_LENGTH('Cars', 'Stock') IS NULL EXEC(N'ALTER TABLE Cars ADD Stock INT NOT NULL CONSTRAINT DF_Cars_Stock DEFAULT 5')",
        "IF COL_LENGTH('Cars', 'Status') IS NULL EXEC(N'ALTER TABLE Cars ADD Status NVARCHAR(100) NOT NULL CONSTRAINT DF_Cars_Status DEFAULT N''Sẵn sàng giao''')",
        "IF COL_LENGTH('Cars', 'VinPrefix') IS NULL EXEC(N'ALTER TABLE Cars ADD VinPrefix NVARCHAR(100) NULL')",
        "IF COL_LENGTH('Cars', 'Power') IS NULL EXEC(N'ALTER TABLE Cars ADD Power NVARCHAR(200) NULL')",
        "IF COL_LENGTH('Cars', 'Torque') IS NULL EXEC(N'ALTER TABLE Cars ADD Torque NVARCHAR(200) NULL')",
        "IF COL_LENGTH('Cars', 'Drivetrain') IS NULL EXEC(N'ALTER TABLE Cars ADD Drivetrain NVARCHAR(150) NULL')",
        "IF COL_LENGTH('Cars', 'Dimensions') IS NULL EXEC(N'ALTER TABLE Cars ADD Dimensions NVARCHAR(150) NULL')",
        "IF COL_LENGTH('Cars', 'Wheelbase') IS NULL EXEC(N'ALTER TABLE Cars ADD Wheelbase NVARCHAR(100) NULL')",
        "IF COL_LENGTH('Cars', 'GroundClearance') IS NULL EXEC(N'ALTER TABLE Cars ADD GroundClearance NVARCHAR(100) NULL')",
        "IF COL_LENGTH('Cars', 'FuelConsumption') IS NULL EXEC(N'ALTER TABLE Cars ADD FuelConsumption NVARCHAR(150) NULL')",
        "IF COL_LENGTH('Cars', 'SafetyFeatures') IS NULL EXEC(N'ALTER TABLE Cars ADD SafetyFeatures NVARCHAR(MAX) NULL')",
        "IF COL_LENGTH('Cars', 'PriceNumeric') IS NULL EXEC(N'ALTER TABLE Cars ADD PriceNumeric DECIMAL(18,2) NOT NULL CONSTRAINT DF_Cars_PriceNumeric DEFAULT 0')",
        "IF COL_LENGTH('Accessories', 'Stock') IS NULL EXEC(N'ALTER TABLE Accessories ADD Stock INT NOT NULL CONSTRAINT DF_Accessories_Stock DEFAULT 20')",
        "IF COL_LENGTH('Accessories', 'Status') IS NULL EXEC(N'ALTER TABLE Accessories ADD Status NVARCHAR(100) NOT NULL CONSTRAINT DF_Accessories_Status DEFAULT N''Còn hàng''')",
        "IF COL_LENGTH('Accessories', 'Brand') IS NULL EXEC(N'ALTER TABLE Accessories ADD Brand NVARCHAR(150) NULL')",
        "IF COL_LENGTH('Accessories', 'Origin') IS NULL EXEC(N'ALTER TABLE Accessories ADD Origin NVARCHAR(150) NULL')",
        "IF COL_LENGTH('Accessories', 'Dimensions') IS NULL EXEC(N'ALTER TABLE Accessories ADD Dimensions NVARCHAR(200) NULL')",
        "IF COL_LENGTH('Accessories', 'PowerOrCapacity') IS NULL EXEC(N'ALTER TABLE Accessories ADD PowerOrCapacity NVARCHAR(250) NULL')",
        "IF COL_LENGTH('Accessories', 'Installation') IS NULL EXEC(N'ALTER TABLE Accessories ADD Installation NVARCHAR(250) NULL')",
        "IF COL_LENGTH('Accessories', 'Features') IS NULL EXEC(N'ALTER TABLE Accessories ADD Features NVARCHAR(MAX) NULL')",
        "IF COL_LENGTH('Users', 'EmailVerified') IS NULL EXEC(N'ALTER TABLE Users ADD EmailVerified BIT NOT NULL CONSTRAINT DF_Users_EmailVerified DEFAULT 1')",
        "IF COL_LENGTH('Users', 'EmailOtpCode') IS NULL EXEC(N'ALTER TABLE Users ADD EmailOtpCode NVARCHAR(20) NULL')",
        "IF COL_LENGTH('Users', 'EmailOtpExpiry') IS NULL EXEC(N'ALTER TABLE Users ADD EmailOtpExpiry DATETIME2 NULL')",
        "IF COL_LENGTH('Users', 'ResetOtpCode') IS NULL EXEC(N'ALTER TABLE Users ADD ResetOtpCode NVARCHAR(20) NULL')",
        "IF COL_LENGTH('Users', 'ResetOtpExpiry') IS NULL EXEC(N'ALTER TABLE Users ADD ResetOtpExpiry DATETIME2 NULL')",
        "IF COL_LENGTH('ChatMessages', 'SessionId') IS NULL EXEC(N'ALTER TABLE ChatMessages ADD SessionId NVARCHAR(100) NOT NULL CONSTRAINT DF_ChatMessages_SessionId DEFAULT N''''')",
        "IF COL_LENGTH('ChatMessages', 'SenderEmail') IS NULL EXEC(N'ALTER TABLE ChatMessages ADD SenderEmail NVARCHAR(200) NULL')",
        "IF COL_LENGTH('News', 'Views') IS NULL EXEC(N'ALTER TABLE News ADD Views INT NOT NULL CONSTRAINT DF_News_Views DEFAULT 0')",
        "IF COL_LENGTH('News', 'UpdatedAt') IS NULL EXEC(N'ALTER TABLE News ADD UpdatedAt DATETIME2 NULL')",
        "IF COL_LENGTH('TradeInValuations', 'ImageUrl') IS NULL EXEC(N'ALTER TABLE TradeInValuations ADD ImageUrl NVARCHAR(MAX) NULL')",
        "IF COL_LENGTH('TradeInValuations', 'TargetCarModel') IS NULL EXEC(N'ALTER TABLE TradeInValuations ADD TargetCarModel NVARCHAR(200) NULL')",
        "IF COL_LENGTH('TradeInValuations', 'EstimatedPrice') IS NULL EXEC(N'ALTER TABLE TradeInValuations ADD EstimatedPrice DECIMAL(18,2) NULL')",
        "IF COL_LENGTH('TradeInValuations', 'AdminNote') IS NULL EXEC(N'ALTER TABLE TradeInValuations ADD AdminNote NVARCHAR(MAX) NULL')",
        "IF COL_LENGTH('ServiceHistoryRecords', 'UserId') IS NULL EXEC(N'ALTER TABLE ServiceHistoryRecords ADD UserId INT NULL; ALTER TABLE ServiceHistoryRecords ADD CONSTRAINT FK_ServiceHistoryRecords_Users FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE NO ACTION;')",
        "IF COL_LENGTH('ServiceHistoryRecords', 'ServiceAppointmentId') IS NULL EXEC(N'ALTER TABLE ServiceHistoryRecords ADD ServiceAppointmentId INT NULL; ALTER TABLE ServiceHistoryRecords ADD CONSTRAINT FK_ServiceHistoryRecords_ServiceAppointments FOREIGN KEY (ServiceAppointmentId) REFERENCES ServiceAppointments(Id) ON DELETE SET NULL;')",
        "IF COL_LENGTH('CustomerLeads', 'UserId') IS NULL EXEC(N'ALTER TABLE CustomerLeads ADD UserId INT NULL; ALTER TABLE CustomerLeads ADD CONSTRAINT FK_CustomerLeads_Users FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE SET NULL;')",
        "IF COL_LENGTH('CustomerLeads', 'CarId') IS NULL EXEC(N'ALTER TABLE CustomerLeads ADD CarId INT NULL; ALTER TABLE CustomerLeads ADD CONSTRAINT FK_CustomerLeads_Cars FOREIGN KEY (CarId) REFERENCES Cars(Id) ON DELETE SET NULL;')",
        "IF COL_LENGTH('CarDepositBookings', 'PurchaseStep') IS NULL EXEC(N'ALTER TABLE CarDepositBookings ADD PurchaseStep INT NOT NULL CONSTRAINT DF_Dep_Step DEFAULT 1')",
        "IF COL_LENGTH('CarDepositBookings', 'PaymentType') IS NULL EXEC(N'ALTER TABLE CarDepositBookings ADD PaymentType NVARCHAR(100) NULL')",
        "IF COL_LENGTH('CarDepositBookings', 'OwnerIdCard') IS NULL EXEC(N'ALTER TABLE CarDepositBookings ADD OwnerIdCard NVARCHAR(50) NULL')",
        "IF COL_LENGTH('CarDepositBookings', 'IdCardFrontUrl') IS NULL EXEC(N'ALTER TABLE CarDepositBookings ADD IdCardFrontUrl NVARCHAR(MAX) NULL')",
        "IF COL_LENGTH('CarDepositBookings', 'IdCardBackUrl') IS NULL EXEC(N'ALTER TABLE CarDepositBookings ADD IdCardBackUrl NVARCHAR(MAX) NULL')",
        "IF COL_LENGTH('CarDepositBookings', 'BankName') IS NULL EXEC(N'ALTER TABLE CarDepositBookings ADD BankName NVARCHAR(150) NULL')",
        "IF COL_LENGTH('CarDepositBookings', 'LoanPercent') IS NULL EXEC(N'ALTER TABLE CarDepositBookings ADD LoanPercent INT NOT NULL CONSTRAINT DF_Dep_LoanPct DEFAULT 70')",
        "IF COL_LENGTH('CarDepositBookings', 'LoanMonths') IS NULL EXEC(N'ALTER TABLE CarDepositBookings ADD LoanMonths INT NOT NULL CONSTRAINT DF_Dep_LoanMos DEFAULT 60')",
        "IF COL_LENGTH('CarDepositBookings', 'OwnerAddress') IS NULL EXEC(N'ALTER TABLE CarDepositBookings ADD OwnerAddress NVARCHAR(300) NULL')",
        "IF COL_LENGTH('CarDepositBookings', 'RegistrationProvince') IS NULL EXEC(N'ALTER TABLE CarDepositBookings ADD RegistrationProvince NVARCHAR(100) NULL')",
        "IF COL_LENGTH('CarDepositBookings', 'AssignedVin') IS NULL EXEC(N'ALTER TABLE CarDepositBookings ADD AssignedVin NVARCHAR(60) NULL')",
        "IF COL_LENGTH('CarDepositBookings', 'LicensePlateAssigned') IS NULL EXEC(N'ALTER TABLE CarDepositBookings ADD LicensePlateAssigned NVARCHAR(40) NULL')",
        "IF COL_LENGTH('CarDepositBookings', 'RemainingAmount') IS NULL EXEC(N'ALTER TABLE CarDepositBookings ADD RemainingAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Dep_Rem DEFAULT 0')",
        "IF COL_LENGTH('CarDepositBookings', 'RemainingPaid') IS NULL EXEC(N'ALTER TABLE CarDepositBookings ADD RemainingPaid BIT NOT NULL CONSTRAINT DF_Dep_RemPaid DEFAULT 0')",
        "IF COL_LENGTH('CarDepositBookings', 'TradeInDeduction') IS NULL EXEC(N'ALTER TABLE CarDepositBookings ADD TradeInDeduction DECIMAL(18,2) NOT NULL CONSTRAINT DF_Dep_Trade DEFAULT 0')",
        "IF COL_LENGTH('CarDepositBookings', 'DeliveryDate') IS NULL EXEC(N'ALTER TABLE CarDepositBookings ADD DeliveryDate DATETIME2 NULL')",
        "IF COL_LENGTH('TradeInValuations', 'InspectionDate') IS NULL EXEC(N'ALTER TABLE TradeInValuations ADD InspectionDate DATETIME2 NULL')",
        "IF COL_LENGTH('TradeInValuations', 'InspectionLocation') IS NULL EXEC(N'ALTER TABLE TradeInValuations ADD InspectionLocation NVARCHAR(150) NULL')",
        "IF COL_LENGTH('TradeInValuations', 'InspectionScore') IS NULL EXEC(N'ALTER TABLE TradeInValuations ADD InspectionScore NVARCHAR(300) NULL')",
        "IF COL_LENGTH('TradeInValuations', 'CustomerDecision') IS NULL EXEC(N'ALTER TABLE TradeInValuations ADD CustomerDecision NVARCHAR(100) NULL')"
    };
    foreach (var sql in alterColumns) ExecSql(sql);

    // 3. Làm sạch dữ liệu mồ côi & chuẩn hóa toàn vẹn dữ liệu (sau khi mọi cột đã tồn tại)
    var cleanupQueries = new[]
    {
        "UPDATE Orders SET UserId = NULL WHERE UserId IS NOT NULL AND UserId NOT IN (SELECT Id FROM Users)",
        "UPDATE Notifications SET UserId = NULL WHERE UserId IS NOT NULL AND UserId NOT IN (SELECT Id FROM Users)",
        "UPDATE ChatMessages SET UserId = NULL WHERE UserId IS NOT NULL AND UserId NOT IN (SELECT Id FROM Users)",
        "UPDATE News SET AuthorId = NULL WHERE AuthorId IS NOT NULL AND AuthorId NOT IN (SELECT Id FROM Users)",
        "UPDATE TestDriveBookings SET UserId = NULL WHERE UserId IS NOT NULL AND UserId NOT IN (SELECT Id FROM Users)",
        "UPDATE TestDriveBookings SET CarId = NULL WHERE CarId IS NOT NULL AND CarId NOT IN (SELECT Id FROM Cars)",
        "UPDATE ServiceAppointments SET UserId = NULL WHERE UserId IS NOT NULL AND UserId NOT IN (SELECT Id FROM Users)",
        "UPDATE TradeInValuations SET UserId = NULL WHERE UserId IS NOT NULL AND UserId NOT IN (SELECT Id FROM Users)",
        "UPDATE CarDepositBookings SET UserId = NULL WHERE UserId IS NOT NULL AND UserId NOT IN (SELECT Id FROM Users)",
        "UPDATE CarDepositBookings SET CarId = NULL WHERE CarId IS NOT NULL AND CarId NOT IN (SELECT Id FROM Cars)",
        "UPDATE ProductReviews SET UserId = NULL WHERE UserId IS NOT NULL AND UserId NOT IN (SELECT Id FROM Users)",
        "UPDATE ServiceHistoryRecords SET UserId = NULL WHERE UserId IS NOT NULL AND UserId NOT IN (SELECT Id FROM Users)",
        "UPDATE ServiceHistoryRecords SET ServiceAppointmentId = NULL WHERE ServiceAppointmentId IS NOT NULL AND ServiceAppointmentId NOT IN (SELECT Id FROM ServiceAppointments)",
        "UPDATE CustomerLeads SET UserId = NULL WHERE UserId IS NOT NULL AND UserId NOT IN (SELECT Id FROM Users)",
        "UPDATE CustomerLeads SET CarId = NULL WHERE CarId IS NOT NULL AND CarId NOT IN (SELECT Id FROM Cars)",
        "DELETE FROM VehicleUnits WHERE CarId NOT IN (SELECT Id FROM Cars)",
        "UPDATE VehicleUnits SET DealerId = NULL WHERE DealerId IS NOT NULL AND DealerId NOT IN (SELECT Id FROM Dealers)",
        "UPDATE VehicleUnits SET CarDepositBookingId = NULL WHERE CarDepositBookingId IS NOT NULL AND CarDepositBookingId NOT IN (SELECT Id FROM CarDepositBookings)",
        "UPDATE OrderItems SET AccessoryId = NULL WHERE AccessoryId IS NOT NULL AND AccessoryId NOT IN (SELECT Id FROM Accessories)",
        "DELETE FROM WishlistItems WHERE UserId NOT IN (SELECT Id FROM Users)",
        "UPDATE Cars SET Stock = 0 WHERE Stock < 0",
        "UPDATE Cars SET Status = CASE WHEN Stock = 0 THEN N'Tạm hết hàng' WHEN Stock < 3 THEN N'Đặt trước' ELSE N'Sẵn sàng giao' END WHERE Status IS NULL OR LTRIM(RTRIM(Status)) = '' OR (Stock = 0 AND Status <> N'Tạm hết hàng') OR (Stock > 0 AND Stock < 3 AND Status = N'Sẵn sàng giao')",
        "UPDATE Accessories SET Stock = 0 WHERE Stock < 0",
        "UPDATE Accessories SET Status = CASE WHEN Stock = 0 THEN N'Tạm hết hàng' WHEN Stock < 8 THEN N'Đặt trước' ELSE N'Còn hàng' END WHERE Status IS NULL OR LTRIM(RTRIM(Status)) = '' OR (Stock = 0 AND Status <> N'Tạm hết hàng') OR (Stock > 0 AND Stock < 8 AND Status = N'Còn hàng')",
        "UPDATE ProductReviews SET Rating = 5 WHERE Rating < 1 OR Rating > 5",
        "UPDATE News SET Views = 0 WHERE Views < 0",
        "UPDATE ServiceHistoryRecords SET MileageKm = 0 WHERE MileageKm < 0",
        "UPDATE ServiceHistoryRecords SET TotalCost = 0 WHERE TotalCost < 0"
    };
    foreach (var sql in cleanupQueries) ExecSql(sql);

    DbSeeder.Seed(db);

    // Chuyển ảnh /uploads/... hiện có thành Data URI trong CSDL để mang sang máy khác vẫn hiển thị đầy đủ
    var webRoot = app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
    string? ToDataUriIfLocal(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !url.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            return null;
        var rel = url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(webRoot, rel);
        if (!File.Exists(fullPath)) return null;
        var ext = Path.GetExtension(fullPath).ToLowerInvariant();
        var mime = ext switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            ".bmp" => "image/bmp",
            _ => "image/jpeg"
        };
        var bytes = File.ReadAllBytes(fullPath);
        return $"data:{mime};base64,{Convert.ToBase64String(bytes)}";
    }

    bool imgMigrated = false;
    foreach (var c in db.Cars.Where(x => x.PriceNumeric == 0 && x.Price != "").ToList())
    {
        var digits = new string(c.Price.Where(char.IsDigit).ToArray());
        if (decimal.TryParse(digits, out var pn) && pn > 0)
        {
            c.PriceNumeric = pn;
            imgMigrated = true;
        }
    }
    foreach (var c in db.Cars.Where(x => x.ImageUrl != null && x.ImageUrl.StartsWith("/uploads/")).ToList())
    {
        var dataUri = ToDataUriIfLocal(c.ImageUrl);
        if (dataUri != null) { c.ImageUrl = dataUri; imgMigrated = true; }
    }
    foreach (var a in db.Accessories.Where(x => x.ImageUrl != null && x.ImageUrl.StartsWith("/uploads/")).ToList())
    {
        var dataUri = ToDataUriIfLocal(a.ImageUrl);
        if (dataUri != null) { a.ImageUrl = dataUri; imgMigrated = true; }
    }
    foreach (var n in db.News.Where(x => x.ImageUrl != null && x.ImageUrl.StartsWith("/uploads/")).ToList())
    {
        var dataUri = ToDataUriIfLocal(n.ImageUrl);
        if (dataUri != null) { n.ImageUrl = dataUri; imgMigrated = true; }
    }
    if (imgMigrated) db.SaveChanges();
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "Could not initialize or seed database. Check database connection string.");
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "SAMEORIGIN";
    ctx.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    ctx.Response.Headers["Content-Security-Policy"] =
        "default-src 'self' https: data: blob:; " +
        "script-src 'self' 'unsafe-inline' 'unsafe-eval' https://cdn.jsdelivr.net; " +
        "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; " +
        "font-src 'self' https://fonts.gstatic.com data:; " +
        "img-src 'self' https: data: blob:; " +
        "frame-src 'self' https://maps.google.com https://www.google.com;";
    await next();
});

app.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}");

app.UseHttpsRedirection();
app.UseResponseCompression();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
