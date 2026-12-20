<style>
  h2, h3 { page-break-after: avoid; break-after: avoid; }
  .mermaid {
    display: flex !important;
    justify-content: center !important;
    page-break-inside: avoid !important;
    break-inside: avoid !important;
  }
  .mermaid svg {
    max-width: 100% !important;
    max-height: 760px !important;
    width: auto !important;
    height: auto !important;
  }
</style>

# TÀI LIỆU THIẾT KẾ SƠ ĐỒ UML — PHÂN HỆ QUẢN TRỊ VIÊN (CHỨC NĂNG #11 – #15)

> **Phạm vi tài liệu:** Tài liệu đặc tả 5 chức năng nâng cao thuộc Phân hệ Quản trị viên (**#11 – #15**) dựa trên mã nguồn thực tế của **AutoGarageMVC** (`AdminController`, `DocumentController`, `AutoGarageDbContext`, `ClosedXML`, `EmailSmsService` và các Razor Views).

## Bảng Tổng Hợp Chức Năng

| STT | Tên chức năng | Nhóm người dùng | Thành phần mã nguồn chính |
| :---: | :--- | :--- | :--- |
| 11 | Quản lý Kho xe vật lý theo từng Số khung (VIN) | Quản trị viên (Admin) | `AdminController` (`VehicleUnits`, `SaveVehicleUnit`, `DeleteVehicleUnit`), `Views/Admin/VehicleUnits.cshtml`, `VehicleUnit`, `Car`, `Dealer`, `CarDepositBooking` |
| 12 | Quản lý Hệ thống Đại lý / Showroom & Bản đồ Google Maps | Quản trị viên (Admin) | `AdminController` (`Dealers`, `SaveDealer`, `DeleteDealer`), `Views/Admin/Dealers.cshtml`, `Dealer`, Google Maps Embed |
| 13 | In / Xuất Hóa đơn bán hàng & Hợp đồng đặt cọc giữ xe (PDF A4) | Quản trị viên (Admin), Khách hàng (chủ sở hữu) | `DocumentController` (`OrderInvoice`, `DepositContract`), `Views/Document/OrderInvoice.cshtml`, `Views/Document/DepositContract.cshtml`, `Order`, `OrderItem`, `CarDepositBooking`, `VehicleUnit`, `Car`, `User` |
| 14 | Xuất báo cáo Excel (`.xlsx`) Đơn hàng & Đặt cọc giữ xe | Quản trị viên (Admin) | `AdminController` (`ExportOrdersExcel`, `ExportDepositsExcel`), `ClosedXML.Excel.XLWorkbook`, `Views/Admin/Orders.cshtml`, `Deposits.cshtml`, `Dashboard.cshtml`, `Order`, `CarDepositBooking` |
| 15 | Quản lý Hồ sơ Lịch sử bảo dưỡng (VIN) & Đồng bộ tự động | Quản trị viên (Admin) | `AdminController` (`ServiceHistory`, `SaveServiceHistory`, `DeleteServiceHistory`, `UpdateServiceAppointmentStatus`), `Views/Admin/ServiceHistory.cshtml`, `ServiceHistoryRecord`, `ServiceAppointment`, `Notification`, `EmailSmsService` |

---

## 11. Chức năng #11: Quản Lý Kho Xe Vật Lý Theo Từng Số Khung (VIN)

- **Controller / Actions:** `AdminController` (`[Authorize(Roles = "admin")]`): `VehicleUnits(string? search)`, `SaveVehicleUnit(VehicleUnit model)`, `DeleteVehicleUnit(int id)`
- **Views / Services / Entities:** `Views/Admin/VehicleUnits.cshtml`, `AutoGarageDbContext`, `VehicleUnit`, `Car`, `Dealer`, `CarDepositBooking`.

### 11.1. Use Case Diagram

```mermaid
flowchart LR
  AD["Quản trị viên (Admin)"]

  subgraph SYS["Hệ thống AutoGarageMVC — Quản lý Kho xe theo số VIN"]
    UC_List(["Xem & tìm kiếm xe theo VIN / số máy / dòng xe"])
    UC_Add(["Nhập xe mới vào kho theo số VIN"])
    UC_Edit(["Cập nhật màu sắc, đại lý & trạng thái xe"])
    UC_Del(["Xóa hồ sơ xe khỏi kho VIN"])
    UC_Dup(["Kiểm tra trùng số khung VIN"])
    UC_Meta(["Nạp danh mục Car & Dealer đang hoạt động"])
  end

  AD --> UC_List
  AD --> UC_Add
  AD --> UC_Edit
  AD --> UC_Del
  UC_List -.->|"«include»"| UC_Meta
  UC_Add -.->|"«include»"| UC_Dup
```

### 11.2. Sequence Diagram

```mermaid
sequenceDiagram
  actor AD as "Quản trị viên"
  participant View as "Views/Admin/VehicleUnits"
  participant Ctrl as "AdminController"
  participant DB as "AutoGarageDbContext"

  AD->>Ctrl: GET /Admin/VehicleUnits(search)
  Ctrl->>DB: Truy vấn VehicleUnits Include(Car, Dealer) + lọc search
  Ctrl->>DB: Lấy danh sách Cars & Dealers(IsActive)
  DB-->>Ctrl: List~VehicleUnit~, ViewBag.Cars, ViewBag.Dealers
  Ctrl-->>View: Render bảng kho xe VIN

  alt Thêm mới hoặc Cập nhật (POST /Admin/SaveVehicleUnit)
    AD->>Ctrl: Điền modal & POST SaveVehicleUnit(model)
    alt VinNumber rỗng
      Ctrl-->>View: Redirect VehicleUnits + Toast lỗi "Thiếu số VIN"
    else VinNumber hợp lệ (Trim + ToUpper)
      alt model.Id == 0
        Ctrl->>DB: Any(v => v.VinNumber == model.VinNumber)
        alt Trùng số VIN
          Ctrl-->>View: Redirect VehicleUnits + Toast lỗi "Trùng số VIN"
        else Không trùng
          Ctrl->>DB: Add(model) & SaveChanges()
          Ctrl-->>View: Redirect VehicleUnits + Toast thành công
        end
      else model.Id > 0
        Ctrl->>DB: Find(model.Id), cập nhật trường & SaveChanges()
        Ctrl-->>View: Redirect VehicleUnits + Toast cập nhật
      end
    end
  else Xóa xe (POST /Admin/DeleteVehicleUnit)
    AD->>Ctrl: Xác nhận xóa & POST DeleteVehicleUnit(id)
    Ctrl->>DB: Find(id) -> Remove(u) -> SaveChanges()
    Ctrl-->>View: Redirect VehicleUnits + Toast "Đã xóa"
  end
```

### 11.3. Activity Diagram

```mermaid
%%{init: {'flowchart': {'rankSpacing': 22, 'nodeSpacing': 18, 'padding': 6}}}%%
flowchart TD
  Start(("Bắt đầu"))
  A1["Mở /Admin/VehicleUnits & lọc VIN"]
  D1{"Admin chọn thao tác nào?"}
  A2["Mở modal nhập/sửa thông tin VIN"]
  D2{"VinNumber hợp lệ & không trùng?"}
  A3["Báo Toast lỗi thiếu/trùng VIN"]
  A4["Lưu hoặc cập nhật VehicleUnit"]
  A5["Xác nhận & xóa VehicleUnit"]
  End((("Kết thúc")))

  Start --> A1 --> D1
  D1 -->|"Thêm / Sửa"| A2 --> D2
  D2 -->|"Không"| A3 --> End
  D2 -->|"Có"| A4 --> End
  D1 -->|"Xóa"| A5 --> End
```

### 11.4. Class Diagram

```mermaid
classDiagram
  class AdminController {
    -AutoGarageDbContext _db
    +VehicleUnits(string? search) IActionResult
    +SaveVehicleUnit(VehicleUnit model) IActionResult
    +DeleteVehicleUnit(int id) IActionResult
  }

  class AutoGarageDbContext {
    +DbSet~VehicleUnit~ VehicleUnits
    +DbSet~Car~ Cars
    +DbSet~Dealer~ Dealers
  }

  class VehicleUnit {
    +int Id
    +int CarId
    +int? DealerId
    +int? CarDepositBookingId
    +string VinNumber
    +string? EngineNumber
    +string ExteriorColor
    +string InteriorColor
    +string Status
    +string? Note
    +DateTime ArrivalDate
    +DateTime CreatedAt
  }

  class Car {
    +int Id
    +string Name
    +string Brand
    +int Stock
    +string Status
  }

  class Dealer {
    +int Id
    +string Name
    +string City
    +bool IsActive
  }

  class CarDepositBooking {
    +int Id
    +string DepositCode
    +string PaymentStatus
  }

  AdminController --> AutoGarageDbContext : uses
  AdminController ..> VehicleUnit : CRUD
  Car "1" --> "0..*" VehicleUnit : instances
  Dealer "0..1" --> "0..*" VehicleUnit : stores
  CarDepositBooking "0..1" --> "0..*" VehicleUnit : reserves
```

---

## 12. Chức năng #12: Quản Lý Hệ Thống Đại Lý / Showroom & Bản Đồ Google Maps

- **Controller / Actions:** `AdminController` (`[Authorize(Roles = "admin")]`): `Dealers()`, `SaveDealer(Dealer model)`, `DeleteDealer(int id)`
- **Views / Services / Entities:** `Views/Admin/Dealers.cshtml`, `AutoGarageDbContext`, `Dealer`, Google Maps Embed (`https://maps.google.com/maps?q=...&output=embed`).

> [!NOTE]
> Trong `Admin/VehicleUnits.cshtml`, danh sách đại lý được nạp động từ `_db.Dealers.Where(d => d.IsActive)`. Tuy nhiên ở hai màn hình phía khách hàng là `Views/Cars/TestDrive.cshtml` và `Views/Deposit/Index.cshtml`, danh sách đại lý hiện vẫn đang khai báo mảng tĩnh trong Razor View chứ chưa truy vấn từ bảng `Dealers`.

### 12.1. Use Case Diagram

```mermaid
flowchart LR
  AD["Quản trị viên (Admin)"]
  GM["Google Maps Embed"]

  subgraph SYS["Hệ thống AutoGarageMVC — Quản lý Đại lý & Bản đồ"]
    UC_List(["Xem danh sách đại lý / showroom"])
    UC_Map(["Xem vị trí showroom trên bản đồ Google Maps"])
    UC_Add(["Thêm mới đại lý & tọa độ GPS"])
    UC_Edit(["Chỉnh sửa thông tin & trạng thái hoạt động"])
    UC_Del(["Xóa đại lý / showroom"])
  end

  AD --> UC_List
  AD --> UC_Map
  AD --> UC_Add
  AD --> UC_Edit
  AD --> UC_Del
  UC_Map -.->|"«include»"| GM
```

### 12.2. Sequence Diagram

```mermaid
sequenceDiagram
  actor AD as "Quản trị viên"
  participant View as "Views/Admin/Dealers"
  participant Ctrl as "AdminController"
  participant DB as "AutoGarageDbContext"
  participant Maps as "Google Maps Embed"

  AD->>Ctrl: GET /Admin/Dealers
  Ctrl->>DB: Dealers.OrderBy(Id).ToList()
  DB-->>Ctrl: List~Dealer~
  Ctrl-->>View: Render bảng đại lý & iframe bản đồ mặc định
  View->>Maps: Tải bản đồ theo địa chỉ showroom đầu tiên

  alt Xem nhanh bản đồ của 1 đại lý
    AD->>View: Bấm nút "Bản đồ" (previewMap)
    View->>Maps: Cập nhật iframe src với địa chỉ showroom được chọn
    Maps-->>AD: Hiển thị vị trí trên Google Maps
  else Thêm / Sửa đại lý (POST /Admin/SaveDealer)
    AD->>Ctrl: Nhập modal & POST SaveDealer(model)
    alt Thiếu Name hoặc Address
      Ctrl-->>View: Redirect Dealers + Toast lỗi "Thiếu thông tin"
    else Hợp lệ
      alt model.Id == 0
        Ctrl->>DB: Add(model) & SaveChanges()
      else model.Id > 0
        Ctrl->>DB: Find(model.Id), cập nhật trường & SaveChanges()
      end
      Ctrl-->>View: Redirect Dealers + Toast thành công
    end
  else Xóa đại lý (POST /Admin/DeleteDealer)
    AD->>Ctrl: Xác nhận & POST DeleteDealer(id)
    Ctrl->>DB: Find(id) -> Remove(d) -> SaveChanges()
    Ctrl-->>View: Redirect Dealers + Toast "Đã xóa"
  end
```

### 12.3. Activity Diagram

```mermaid
%%{init: {'flowchart': {'rankSpacing': 22, 'nodeSpacing': 18, 'padding': 6}}}%%
flowchart TD
  Start(("Bắt đầu"))
  A1["Mở /Admin/Dealers tải DS & Maps"]
  D1{"Admin chọn thao tác nào?"}
  A2["Đổi iframe Google Maps theo địa chỉ"]
  A3["Mở modal nhập thông tin đại lý"]
  D2{"Tên và Địa chỉ khác rỗng?"}
  A4["Báo Toast lỗi thiếu thông tin"]
  A5["Lưu hoặc cập nhật Dealer vào DB"]
  A6["Xác nhận & xóa Dealer"]
  End((("Kết thúc")))

  Start --> A1 --> D1
  D1 -->|"Xem bản đồ"| A2 --> End
  D1 -->|"Thêm / Sửa"| A3 --> D2
  D2 -->|"Không"| A4 --> End
  D2 -->|"Có"| A5 --> End
  D1 -->|"Xóa"| A6 --> End
```

### 12.4. Class Diagram

```mermaid
classDiagram
  class AdminController {
    -AutoGarageDbContext _db
    +Dealers() IActionResult
    +SaveDealer(Dealer model) IActionResult
    +DeleteDealer(int id) IActionResult
  }

  class AutoGarageDbContext {
    +DbSet~Dealer~ Dealers
  }

  class Dealer {
    +int Id
    +string Name
    +string City
    +string Address
    +string Phone
    +string WorkingHours
    +double Latitude
    +double Longitude
    +bool IsActive
    +DateTime CreatedAt
  }

  class DealersView {
    +previewMap(address, name) void
    +openDealerModal() void
    +editDealer(d) void
  }

  AdminController --> AutoGarageDbContext : uses
  AdminController ..> Dealer : CRUD
  AdminController ..> DealersView : renders
```

---

## 13. Chức năng #13: In / Xuất Hóa Đơn Bán Hàng & Hợp Đồng Đặt Cọc Giữ Xe (PDF Chuẩn A4)

- **Controller / Actions:** `DocumentController` (`[Authorize]`): `OrderInvoice(int id)`, `DepositContract(int id)`
- **Views / Services / Entities:** `Views/Document/OrderInvoice.cshtml`, `Views/Document/DepositContract.cshtml`, `Views/Admin/Orders.cshtml`, `Views/Admin/Deposits.cshtml`, `AutoGarageDbContext`, `Order`, `OrderItem`, `CarDepositBooking`, `VehicleUnit`, `Car`, `User`.

> [!NOTE]
> `DocumentController` cho phép cả `admin` và khách hàng chính chủ truy cập (`OrderInvoice` / `DepositContract`), nếu không đúng quyền sẽ trả `Forbid()`. Tuy nhiên trên giao diện hiện tại, nút bấm mở 2 trang in PDF này mới được gắn ở `Views/Admin/Orders.cshtml` và `Views/Admin/Deposits.cshtml`, chưa gắn trong `Views/Profile/Index.cshtml`. Việc xuất PDF chuẩn A4 thực hiện phía trình duyệt qua `window.print()` kết hợp CSS `@media print`.

### 13.1. Use Case Diagram

```mermaid
flowchart LR
  AD["Quản trị viên (Admin)"]
  KH["Khách hàng (chủ đơn / cọc)"]

  subgraph SYS["Hệ thống AutoGarageMVC — In / Xuất Chứng Từ PDF A4"]
    UC_Inv(["Xem & in Hóa đơn bán hàng (PDF A4)"])
    UC_Con(["Xem & in Hợp đồng đặt cọc giữ xe (PDF A4)"])
    UC_Auth(["Kiểm tra đăng nhập & quyền sở hữu / Admin"])
    UC_Vin(["Tra cứu số khung VIN giữ chỗ từ VehicleUnits"])
    UC_Print(["Xuất bản in / lưu PDF qua window.print()"])
  end

  AD --> UC_Inv
  AD --> UC_Con
  KH --> UC_Inv
  KH --> UC_Con
  UC_Inv -.->|"«include»"| UC_Auth
  UC_Inv -.->|"«include»"| UC_Print
  UC_Con -.->|"«include»"| UC_Auth
  UC_Con -.->|"«include»"| UC_Vin
  UC_Con -.->|"«include»"| UC_Print
```

### 13.2. Sequence Diagram

```mermaid
sequenceDiagram
  actor U as "Admin / Khách hàng"
  participant DocCtrl as "DocumentController"
  participant DB as "AutoGarageDbContext"
  participant View as "OrderInvoice / DepositContract View"

  alt In Hóa đơn bán hàng (GET /Document/OrderInvoice/{id})
    U->>DocCtrl: GET /Document/OrderInvoice/{id}
    DocCtrl->>DB: Orders.Include(Items).FirstOrDefault(id)
    alt Không tìm thấy đơn hàng
      DocCtrl-->>U: 404 NotFound
    else Không phải Admin và không phải chủ đơn
      DocCtrl-->>U: 403 Forbid
    else Hợp lệ
      DocCtrl-->>View: Render OrderInvoice.cshtml (Layout = null)
      U->>View: Bấm "In / Lưu File PDF Hóa Đơn" (window.print)
    end
  else In Hợp đồng đặt cọc (GET /Document/DepositContract/{id})
    U->>DocCtrl: GET /Document/DepositContract/{id}
    DocCtrl->>DB: CarDepositBookings.Include(Car).FirstOrDefault(id)
    alt Không tìm thấy hồ sơ cọc
      DocCtrl-->>U: 404 NotFound
    else Không phải Admin và không phải chủ cọc
      DocCtrl-->>U: 403 Forbid
    else Hợp lệ
      DocCtrl->>DB: Tìm VehicleUnit gắn cọc hoặc xe sẵn sàng giao
      DB-->>DocCtrl: ViewBag.AssignedUnit
      DocCtrl-->>View: Render DepositContract.cshtml (Layout = null)
      U->>View: Bấm "In / Lưu File PDF Hợp Đồng" (window.print)
    end
  end
```

### 13.3. Activity Diagram

```mermaid
%%{init: {'flowchart': {'rankSpacing': 22, 'nodeSpacing': 18, 'padding': 6}}}%%
flowchart TD
  Start(("Bắt đầu"))
  A1["Gọi /Document/OrderInvoice hoặc DepositContract"]
  D1{"Bản ghi tồn tại trong DB?"}
  A2["Trả về HTTP 404 NotFound"]
  D2{"Là Admin hoặc đúng chủ sở hữu?"}
  A3["Trả về HTTP 403 Forbid"]
  A4["Nạp dữ liệu đơn/cọc & số VIN (nếu cọc)"]
  A5["Render mẫu A4 & gọi window.print()"]
  End((("Kết thúc")))

  Start --> A1 --> D1
  D1 -->|"Không"| A2 --> End
  D1 -->|"Có"| D2
  D2 -->|"Không"| A3 --> End
  D2 -->|"Có"| A4 --> A5 --> End
```

### 13.4. Class Diagram

```mermaid
classDiagram
  class DocumentController {
    -AutoGarageDbContext _db
    +OrderInvoice(int id) IActionResult
    +DepositContract(int id) IActionResult
  }

  class AutoGarageDbContext {
    +DbSet~Order~ Orders
    +DbSet~CarDepositBooking~ CarDepositBookings
    +DbSet~VehicleUnit~ VehicleUnits
    +DbSet~User~ Users
  }

  class Order {
    +int Id
    +string OrderCode
    +string UserEmail
    +string RecipientName
    +string RecipientPhone
    +decimal Subtotal
    +decimal Shipping
    +decimal Discount
    +decimal Total
    +string Status
    +List~OrderItem~ Items
  }

  class OrderItem {
    +int Id
    +int OrderId
    +string Name
    +decimal Price
    +int Qty
  }

  class CarDepositBooking {
    +int Id
    +string DepositCode
    +int? CarId
    +int? UserId
    +string CustomerName
    +string CarName
    +decimal DepositAmount
    +string PaymentStatus
    +string? TransactionRef
  }

  class VehicleUnit {
    +int Id
    +int CarId
    +int? CarDepositBookingId
    +string VinNumber
    +string Status
  }

  DocumentController --> AutoGarageDbContext : queries
  DocumentController ..> Order : rendersInvoice
  DocumentController ..> CarDepositBooking : rendersContract
  DocumentController ..> VehicleUnit : readsVin
  Order "1" *-- "0..*" OrderItem : contains
  CarDepositBooking "0..1" --> "0..*" VehicleUnit : assignedUnit
```

---

## 14. Chức năng #14: Xuất Báo Cáo Excel (`.xlsx`) Cho Đơn Hàng & Đặt Cọc Giữ Xe

- **Controller / Actions:** `AdminController` (`[Authorize(Roles = "admin")]`): `ExportOrdersExcel()`, `ExportDepositsExcel()`
- **Views / Services / Entities:** `Views/Admin/Dashboard.cshtml`, `Views/Admin/Orders.cshtml`, `Views/Admin/Deposits.cshtml`, `ClosedXML.Excel.XLWorkbook`, `AutoGarageDbContext`, `Order`, `OrderItem`, `CarDepositBooking`.

### 14.1. Use Case Diagram

```mermaid
flowchart LR
  AD["Quản trị viên (Admin)"]

  subgraph SYS["Hệ thống AutoGarageMVC — Xuất Báo Cáo Excel (.xlsx)"]
    UC_Ord(["Xuất báo cáo Excel Đơn hàng phụ kiện"])
    UC_Dep(["Xuất báo cáo Excel Đặt cọc giữ xe"])
    UC_Build(["Tạo Workbook & Worksheet bằng ClosedXML"])
    UC_Down(["Trả file .xlsx qua MemoryStream"])
  end

  AD --> UC_Ord
  AD --> UC_Dep
  UC_Ord -.->|"«include»"| UC_Build
  UC_Dep -.->|"«include»"| UC_Build
  UC_Build -.->|"«include»"| UC_Down
```

### 14.2. Sequence Diagram

```mermaid
sequenceDiagram
  actor AD as "Quản trị viên"
  participant View as "Dashboard / Orders / Deposits"
  participant Ctrl as "AdminController"
  participant DB as "AutoGarageDbContext"
  participant XL as "ClosedXML XLWorkbook"

  alt Xuất báo cáo Đơn hàng (GET /Admin/ExportOrdersExcel)
    AD->>View: Nhấn "Xuất Báo Cáo Excel (.xlsx)"
    View->>Ctrl: GET /Admin/ExportOrdersExcel
    Ctrl->>DB: Orders.Include(Items).OrderByDescending(CreatedAt).ToList()
    DB-->>Ctrl: List~Order~
    Ctrl->>XL: Tạo sheet "DonHang", ghi header & 8 cột dữ liệu, AdjustToContents()
    XL-->>Ctrl: MemoryStream (.xlsx)
    Ctrl-->>AD: File BaoCao_DonHang_yyyyMMdd.xlsx
  else Xuất báo cáo Đặt cọc xe (GET /Admin/ExportDepositsExcel)
    AD->>View: Nhấn "Xuất Excel Đặt Cọc (.xlsx)"
    View->>Ctrl: GET /Admin/ExportDepositsExcel
    Ctrl->>DB: CarDepositBookings.OrderByDescending(CreatedAt).ToList()
    DB-->>Ctrl: List~CarDepositBooking~
    Ctrl->>XL: Tạo sheet "DatCocXe", ghi header & 8 cột dữ liệu, AdjustToContents()
    XL-->>Ctrl: MemoryStream (.xlsx)
    Ctrl-->>AD: File BaoCao_DatCocXe_yyyyMMdd.xlsx
  end
```

### 14.3. Activity Diagram

```mermaid
%%{init: {'flowchart': {'rankSpacing': 22, 'nodeSpacing': 18, 'padding': 6}}}%%
flowchart TD
  Start(("Bắt đầu"))
  A1["Admin bấm nút xuất Excel trên Dashboard/bảng"]
  D1{"Chọn loại báo cáo nào?"}
  A2["Truy vấn Orders kèm OrderItems"]
  A3["Truy vấn CarDepositBookings"]
  A4["Tạo XLWorkbook, ghi header & các dòng"]
  A5["Lưu MemoryStream & tải file .xlsx"]
  End((("Kết thúc")))

  Start --> A1 --> D1
  D1 -->|"Đơn hàng"| A2 --> A4
  D1 -->|"Đặt cọc xe"| A3 --> A4
  A4 --> A5 --> End
```

### 14.4. Class Diagram

```mermaid
classDiagram
  class AdminController {
    -AutoGarageDbContext _db
    +ExportOrdersExcel() IActionResult
    +ExportDepositsExcel() IActionResult
  }

  class XLWorkbook {
    +Worksheets IXLWorksheets
    +SaveAs(Stream stream) void
  }

  class AutoGarageDbContext {
    +DbSet~Order~ Orders
    +DbSet~CarDepositBooking~ CarDepositBookings
  }

  class Order {
    +string OrderCode
    +string RecipientName
    +string RecipientPhone
    +string Address
    +string District
    +string Province
    +string Payment
    +string Status
    +decimal Total
    +DateTime CreatedAt
  }

  class CarDepositBooking {
    +string DepositCode
    +string CustomerName
    +string PhoneNumber
    +string CarName
    +string? CarColor
    +decimal DepositAmount
    +string PaymentStatus
    +DateTime CreatedAt
  }

  AdminController --> AutoGarageDbContext : queries
  AdminController ..> XLWorkbook : buildsXlsx
  AdminController ..> Order : exports
  AdminController ..> CarDepositBooking : exports
```

---

## 15. Chức năng #15: Quản Lý Hồ Sơ Lịch Sử Bảo Dưỡng (VIN) Phía Admin & Tự Động Đồng Bộ

- **Controller / Actions:** `AdminController` (`[Authorize(Roles = "admin")]`): `ServiceHistory(string? search)`, `SaveServiceHistory(ServiceHistoryRecord model)`, `DeleteServiceHistory(int id)`, `UpdateServiceAppointmentStatus(int id, string status)`
- **Views / Services / Entities:** `Views/Admin/ServiceHistory.cshtml`, `Views/Admin/ServiceAppointments.cshtml`, `EmailSmsService`, `AutoGarageDbContext`, `ServiceHistoryRecord`, `ServiceAppointment`, `Notification`.

### 15.1. Use Case Diagram

```mermaid
flowchart LR
  AD["Quản trị viên (Admin)"]

  subgraph SYS["Hệ thống AutoGarageMVC — Quản lý Lịch sử bảo dưỡng (VIN)"]
    UC_List(["Xem & tra cứu hồ sơ theo biển số / VIN / tên khách"])
    UC_Add(["Thêm mới hồ sơ bảo dưỡng VIN"])
    UC_Edit(["Cập nhật chi phí, phụ tùng & khuyến nghị"])
    UC_Del(["Xóa hồ sơ lịch sử bảo dưỡng"])
    UC_Sync(["Tự động đồng bộ từ Lịch hẹn Đã hoàn thành"])
    UC_Dedup(["Kiểm tra chống trùng lịch sử bảo dưỡng"])
  end

  AD --> UC_List
  AD --> UC_Add
  AD --> UC_Edit
  AD --> UC_Del
  AD --> UC_Sync
  UC_Sync -.->|"«include»"| UC_Dedup
```

### 15.2. Sequence Diagram

```mermaid
sequenceDiagram
  actor AD as "Quản trị viên"
  participant View as "ServiceHistory / ServiceAppointments"
  participant Ctrl as "AdminController"
  participant DB as "AutoGarageDbContext"
  participant Notify as "EmailSmsService"

  alt Tra cứu / CRUD trực tiếp tại /Admin/ServiceHistory
    AD->>Ctrl: GET /Admin/ServiceHistory(search)
    Ctrl->>DB: Lọc ServiceHistoryRecords theo LicensePlate / VinNumber / CustomerName
    DB-->>Ctrl: List~ServiceHistoryRecord~
    Ctrl-->>View: Render bảng hồ sơ bảo dưỡng

    alt Thêm hoặc Sửa (POST /Admin/SaveServiceHistory)
      AD->>Ctrl: POST SaveServiceHistory(model)
      alt Thiếu LicensePlate hoặc ServicePerformed
        Ctrl-->>View: Redirect ServiceHistory + Toast lỗi
      else Hợp lệ (chuẩn hóa In hoa Biển số & VIN)
        Ctrl->>DB: Add(model) hoặc Find(Id) cập nhật -> SaveChanges()
        Ctrl-->>View: Redirect ServiceHistory + Toast thành công
      end
    else Xóa (POST /Admin/DeleteServiceHistory)
      AD->>Ctrl: POST DeleteServiceHistory(id)
      Ctrl->>DB: Find(id) -> Remove(rec) -> SaveChanges()
      Ctrl-->>View: Redirect ServiceHistory + Toast "Đã xóa"
    end
  else Tự động đồng bộ khi cập nhật Lịch hẹn bảo dưỡng
    AD->>Ctrl: POST /Admin/UpdateServiceAppointmentStatus(id, status)
    Ctrl->>DB: Find(id) & gán app.Status = status
    opt status == "Đã hoàn thành"
      Ctrl->>DB: Kiểm tra Any(ServiceAppointmentId == app.Id hoặc trùng Biển số/Ngày/Hạng mục)
      opt Chưa tồn tại bản ghi lịch sử
        Ctrl->>DB: Add(ServiceHistoryRecord mới từ dữ liệu ServiceAppointment)
      end
    end
    opt app.UserId.HasValue
      Ctrl->>DB: Add(Notification cho khách hàng)
    end
    Ctrl->>DB: SaveChanges()
    Ctrl->>Notify: SendSmsOrZaloZnsAsync(app.PhoneNumber, ...)
    Ctrl-->>View: Redirect ServiceAppointments + Toast thông báo
  end
```

### 15.3. Activity Diagram

```mermaid
%%{init: {'flowchart': {'rankSpacing': 22, 'nodeSpacing': 18, 'padding': 6}}}%%
flowchart TD
  Start(("Bắt đầu"))
  D1{"Luồng Admin thực hiện?"}
  A1["Mở /Admin/ServiceHistory & tra cứu"]
  D2{"Thêm/Sửa hợp lệ hay Xóa?"}
  A2["Báo Toast lỗi thiếu biển số/hạng mục"]
  A3["Lưu, cập nhật hoặc xóa Record"]
  A4["Đổi trạng thái Lịch hẹn bảo dưỡng"]
  D3{"Status = Đã hoàn thành & chưa có LS?"}
  A5["Tự động tạo ServiceHistoryRecord"]
  A6["Lưu Notification & gửi SMS/Zalo"]
  End((("Kết thúc")))

  Start --> D1
  D1 -->|"CRUD Lịch sử VIN"| A1 --> D2
  D2 -->|"Thiếu DL"| A2 --> End
  D2 -->|"Hợp lệ / Xóa"| A3 --> End
  D1 -->|"Cập nhật Lịch hẹn"| A4 --> D3
  D3 -->|"Có"| A5 --> A6 --> End
  D3 -->|"Không"| A6 --> End
```

### 15.4. Class Diagram

```mermaid
classDiagram
  class AdminController {
    -AutoGarageDbContext _db
    -EmailSmsService _notify
    +ServiceHistory(string? search) IActionResult
    +SaveServiceHistory(ServiceHistoryRecord model) IActionResult
    +DeleteServiceHistory(int id) IActionResult
    +UpdateServiceAppointmentStatus(int id, string status) Task~IActionResult~
  }

  class EmailSmsService {
    +SendSmsOrZaloZnsAsync(string? phone, string title, string content) Task~bool~
  }

  class AutoGarageDbContext {
    +DbSet~ServiceHistoryRecord~ ServiceHistoryRecords
    +DbSet~ServiceAppointment~ ServiceAppointments
    +DbSet~Notification~ Notifications
  }

  class ServiceHistoryRecord {
    +int Id
    +int? UserId
    +int? ServiceAppointmentId
    +string LicensePlate
    +string? VinNumber
    +string CarModel
    +string CustomerName
    +string PhoneNumber
    +DateTime ServiceDate
    +int MileageKm
    +string ServicePerformed
    +string? PartsReplaced
    +decimal TotalCost
    +string TechnicianName
    +string? NextServiceRecommendation
    +DateTime CreatedAt
  }

  class ServiceAppointment {
    +int Id
    +int? UserId
    +string CustomerName
    +string PhoneNumber
    +string LicensePlate
    +string CarBrandAndModel
    +string ServicePackage
    +DateTime AppointmentDate
    +string TimeSlot
    +string? CustomerNotes
    +string Status
  }

  class Notification {
    +int Id
    +int? UserId
    +string Title
    +string Content
    +DateTime Date
  }

  AdminController --> AutoGarageDbContext : uses
  AdminController --> EmailSmsService : notifies
  AdminController ..> ServiceHistoryRecord : CRUD_and_autoSync
  AdminController ..> ServiceAppointment : updatesStatus
  AdminController ..> Notification : creates
  ServiceAppointment "0..1" --> "0..*" ServiceHistoryRecord : syncedTo
```
