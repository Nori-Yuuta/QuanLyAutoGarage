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

# TÀI LIỆU THIẾT KẾ SƠ ĐỒ UML — ĐẶT CỌC XE & THANH TOÁN ĐƠN HÀNG QUA WEBHOOK

> **Cập nhật theo mã nguồn hiện tại:** Bổ sung cổng thanh toán chung `PaymentController` (`/Payment/Gateway`) và luồng đối soát tự động qua Webhook/IPN (`VnpayIpn`, `MomoWebhook`, `VietQrWebhook`) cho cả hai nghiệp vụ **Đặt cọc giữ xe** và **Thanh toán đơn hàng phụ kiện**.

## Bảng Tổng Hợp Chức Năng

| STT | Tên chức năng | Nhóm người dùng | Thành phần mã nguồn chính |
| :---: | :--- | :--- | :--- |
| 1 | Cổng đặt cọc giữ xe & Thanh toán Webhook | Khách hàng đã đăng nhập, Cổng thanh toán | `DepositController`, `PaymentController`, `EmailSmsService`, `CarDepositBooking`, `Car`, `CustomerLead`, `Notification` |
| 2 | Đặt hàng phụ kiện & Thanh toán Webhook | Khách hàng đã đăng nhập, Cổng thanh toán | `CheckoutController`, `PaymentController`, `CartService`, `EmailSmsService`, `CheckoutVM`, `Order`, `OrderItem`, `Accessory`, `Event`, `Notification` |

---

## 1. Chức năng #1: Cổng Đặt Cọc Giữ Xe & Thanh Toán Webhook

- **Controller / Actions:**
  - `DepositController`: `Index(int? carId, string? color, string? note, string? dealer)`, `CreateDeposit(CarDepositBooking model, string? dealerName)`
  - `PaymentController`: `Gateway(string type, string code)`, `VnpayIpn(...)`, `MomoWebhook(...)`, `VietQrWebhook(...)`, `ConfirmPaymentInternalAsync(...)`
- **Views / Services / Entities:** `Views/Deposit/Index.cshtml`, `Views/Payment/Gateway.cshtml`, `EmailSmsService`, `AutoGarageDbContext`, `CarDepositBooking`, `Car`, `User`, `CustomerLead`, `Notification`.

> [!NOTE]
> Trong `DepositController` vẫn còn tồn tại hai action cũ `Payment(string depositCode)` và `ConfirmPaymentSuccess(...)`, nhưng luồng hiện tại ở `CreateDeposit` đã điều hướng trực tiếp sang `PaymentController.Gateway` với `type = "deposit"`. Ngoài ra, `VnpayIpn` (HMAC-SHA512) và `MomoWebhook` (HMAC-SHA256) có kiểm tra chữ ký (và hỗ trợ chuỗi `"DEMO_PASS"` khi demo trên `Gateway.cshtml`), còn `VietQrWebhook` hiện nhận trực tiếp `code` và `bankTransId` chưa qua bước kiểm tra chữ ký HMAC.

### 1.1. Use Case Diagram

```mermaid
flowchart LR
  KH["Khách hàng đã đăng nhập"]
  GW["Cổng thanh toán (VietQR / VNPay / MoMo)"]

  subgraph SYS["Hệ thống AutoGarageMVC — Đặt cọc & Thanh toán Webhook"]
    UC_Form(["Chọn xe, màu sắc & mức tiền cọc"])
    UC_Create(["Tạo hồ sơ đặt cọc giữ xe"])
    UC_Auth(["Xác thực tài khoản đăng nhập"])
    UC_Stock(["Trừ tồn kho Car & cập nhật trạng thái"])
    UC_Lead(["Tự động tạo CustomerLead CRM"])
    UC_QR(["Hiển thị cổng thanh toán & mã VietQR"])
    UC_Webhook(["Gửi Webhook/IPN đối soát giao dịch"])
    UC_Sign(["Kiểm tra chữ ký HMAC (VNPay / MoMo)"])
    UC_Update(["Cập nhật Đã thanh toán & gửi thông báo"])
  end

  KH --> UC_Form
  KH --> UC_Create
  UC_Create -.->|"«include»"| UC_Auth
  UC_Create -.->|"«include»"| UC_Stock
  UC_Create -.->|"«include»"| UC_Lead
  UC_Create -.->|"«include»"| UC_QR
  GW --> UC_Webhook
  UC_Webhook -.->|"«extend»"| UC_Sign
  UC_Webhook -.->|"«include»"| UC_Update
```

### 1.2. Sequence Diagram

```mermaid
sequenceDiagram
  actor KH as "Khách hàng"
  participant DepView as "Views/Deposit & Payment/Gateway"
  participant DepCtrl as "DepositController"
  participant PayCtrl as "PaymentController"
  participant Notify as "EmailSmsService"
  participant DB as "AutoGarageDbContext"
  actor PGW as "Cổng TT (VietQR / VNPay / MoMo)"

  KH->>DepCtrl: GET /Deposit/Index(carId)
  alt Chưa đăng nhập
    DepCtrl-->>KH: Redirect /Auth/Login
  else Đã đăng nhập
    DepCtrl->>DB: Lấy danh sách Cars & User
    DB-->>DepCtrl: Cars, User
    DepCtrl-->>DepView: Render trang đặt cọc

    KH->>DepCtrl: Điền form & POST /Deposit/CreateDeposit(model)
    alt Thiếu thông tin / SĐT sai / Cọc < 5 triệu
      DepCtrl-->>DepView: Redirect Index + Toast lỗi
    else Dữ liệu hợp lệ
      DepCtrl->>DB: Add(CarDepositBooking), trừ Car.Stock, Add(CustomerLead), SaveChanges()
      DepCtrl->>Notify: SendEmailAsync & SendSmsOrZaloZnsAsync
      DepCtrl-->>PayCtrl: Redirect /Payment/Gateway(type="deposit", code=DepositCode)
      PayCtrl->>DB: Tìm CarDepositBooking theo DepositCode
      DB-->>PayCtrl: CarDepositBooking
      PayCtrl-->>DepView: Render Gateway.cshtml + ảnh VietQR

      Note over PGW,PayCtrl: Khách quét QR / thanh toán hoặc mô phỏng Webhook trên Gateway
      PGW->>PayCtrl: POST VnpayIpn / MomoWebhook / VietQrWebhook
      alt VNPay hoặc MoMo có SecretKey & Signature
        PayCtrl->>PayCtrl: ComputeHmacSha512 / ComputeHmacSha256
      end
      alt Chữ ký không hợp lệ
        PayCtrl-->>PGW: Trả RspCode="97" / 401 Invalid signature
      else Chữ ký hợp lệ & mã giao dịch thành công (00 / 0)
        PayCtrl->>DB: PaymentStatus="Đã thanh toán", TransactionRef=txRef, Add(Notification), SaveChanges()
        PayCtrl->>Notify: SendEmailAsync & SendSmsOrZaloZnsAsync
        PayCtrl-->>PGW: JSON xác nhận thành công + transactionRef
      end
    end
  end
```

### 1.3. Activity Diagram

```mermaid
%%{init: {'flowchart': {'rankSpacing': 22, 'nodeSpacing': 18, 'padding': 6}}}%%
flowchart TD
  Start(("Bắt đầu"))
  A1["Mở /Deposit & gửi CreateDeposit"]
  D1{"Đã đăng nhập & dữ liệu hợp lệ?"}
  A2["Chuyển Login hoặc báo lỗi"]
  A3["Lưu cọc, trừ Stock & tạo Lead"]
  A4["Mở /Payment/Gateway hiện mã QR"]
  A5["Cổng TT gửi Webhook/IPN về Server"]
  D2{"Chữ ký & kết quả GD hợp lệ?"}
  A6["Trả lỗi 97/401 hoặc thất bại"]
  A7["Cập nhật Đã thanh toán & gửi TB"]
  End((("Kết thúc")))

  Start --> A1 --> D1
  D1 -->|"Không"| A2 --> End
  D1 -->|"Có"| A3 --> A4 --> A5 --> D2
  D2 -->|"Sai"| A6 --> End
  D2 -->|"Đúng"| A7 --> End
```

### 1.4. Class Diagram

```mermaid
classDiagram
  class DepositController {
    -AutoGarageDbContext _db
    -EmailSmsService _notify
    +Index(int? carId, string? color, string? note, string? dealer) IActionResult
    +CreateDeposit(CarDepositBooking model, string? dealerName) Task~IActionResult~
  }

  class PaymentController {
    -AutoGarageDbContext _db
    -IConfiguration _config
    -EmailSmsService _notify
    +Gateway(string type, string code) IActionResult
    +VnpayIpn(string vnp_TxnRef, string vnp_ResponseCode, string? vnp_TransactionNo, string? vnp_SecureHash) Task~IActionResult~
    +MomoWebhook(string orderId, int resultCode, string? transId, string? signature) Task~IActionResult~
    +VietQrWebhook(string code, string? bankTransId) Task~IActionResult~
    -ConfirmPaymentInternalAsync(string code, string txRef, string channel) Task~bool~
    -ComputeHmacSha512(string key, string data) string
    -ComputeHmacSha256(string key, string data) string
  }

  class EmailSmsService {
    +SendEmailAsync(string? toEmail, string subject, string htmlBody) Task~bool~
    +SendSmsOrZaloZnsAsync(string? phone, string title, string content) Task~bool~
  }

  class AutoGarageDbContext {
    +DbSet~Car~ Cars
    +DbSet~User~ Users
    +DbSet~CarDepositBooking~ CarDepositBookings
    +DbSet~CustomerLead~ CustomerLeads
    +DbSet~Notification~ Notifications
  }

  class CarDepositBooking {
    +int Id
    +string DepositCode
    +int? CarId
    +int? UserId
    +string CustomerName
    +string PhoneNumber
    +string? Email
    +string CarName
    +string? CarColor
    +decimal DepositAmount
    +string PaymentMethod
    +string PaymentStatus
    +string? TransactionRef
    +string? Note
    +DateTime CreatedAt
  }

  class Car {
    +int Id
    +string Name
    +string Brand
    +string Price
    +int Stock
    +string Status
  }

  class CustomerLead {
    +int Id
    +string FullName
    +string PhoneNumber
    +string LeadSource
    +string InterestedCarOrService
    +string Stage
    +decimal? ExpectedValue
  }

  class Notification {
    +int Id
    +int? UserId
    +string Title
    +string Content
    +DateTime Date
  }

  DepositController --> AutoGarageDbContext : uses
  DepositController --> EmailSmsService : notifies
  DepositController ..> CarDepositBooking : creates
  DepositController ..> CustomerLead : autoCreates
  PaymentController --> AutoGarageDbContext : uses
  PaymentController --> EmailSmsService : notifies
  PaymentController ..> CarDepositBooking : updatesStatus
  PaymentController ..> Notification : creates
  Car "1" --> "0..*" CarDepositBooking : has
```

---

## 2. Chức năng #2: Đặt Hàng Phụ Kiện & Thanh Toán Qua Webhook

- **Controller / Actions:**
  - `CheckoutController` (`[Authorize]`): `Index()`, `Index(CheckoutVM vm)`
  - `PaymentController`: `Gateway(string type, string code)`, `VnpayIpn(...)`, `MomoWebhook(...)`, `VietQrWebhook(...)`, `ConfirmPaymentInternalAsync(...)`
- **Views / Services / Entities:** `Views/Checkout/Index.cshtml`, `Views/Payment/Gateway.cshtml`, `CartService`, `EmailSmsService`, `CheckoutVM`, `AutoGarageDbContext`, `Order`, `OrderItem`, `Accessory`, `Event`, `Notification`, `User`.

> [!NOTE]
> Trong `Order`, trạng thái thanh toán qua Webhook được lưu trực tiếp vào trường `Status = "Đã thanh toán"` (khác với `CarDepositBooking` có thêm trường `TransactionRef`). Khi gọi `VnpayIpn`, `MomoWebhook` hoặc `VietQrWebhook`, mã `txRef` được trả về trong JSON và ghi vào nội dung thông báo `Notification` + Email/SMS gửi cho khách hàng.

### 2.1. Use Case Diagram

```mermaid
flowchart LR
  KH["Khách hàng đã đăng nhập"]
  GW["Cổng thanh toán (VietQR / VNPay / MoMo)"]

  subgraph SYS["Hệ thống AutoGarageMVC — Thanh toán đơn hàng & Webhook"]
    UC_Form(["Nhập địa chỉ giao hàng & phương thức TT"])
    UC_Coupon(["Áp dụng mã giảm giá Event / Coupon"])
    UC_Order(["Tạo đơn hàng & trừ tồn kho phụ kiện"])
    UC_Gateway(["Mở cổng thanh toán /Payment/Gateway"])
    UC_Webhook(["Gửi Webhook/IPN đối soát giao dịch"])
    UC_Sign(["Kiểm tra chữ ký HMAC (VNPay / MoMo)"])
    UC_Update(["Cập nhật Order Đã thanh toán & gửi TB"])
  end

  KH --> UC_Form
  KH --> UC_Order
  UC_Order -.->|"«extend»"| UC_Coupon
  UC_Order -.->|"«extend»"| UC_Gateway
  GW --> UC_Webhook
  UC_Webhook -.->|"«extend»"| UC_Sign
  UC_Webhook -.->|"«include»"| UC_Update
```

### 2.2. Sequence Diagram

```mermaid
sequenceDiagram
  actor KH as "Khách hàng"
  participant Views as "Checkout & Gateway Views"
  participant ChkCtrl as "CheckoutController"
  participant Cart as "CartService"
  participant PayCtrl as "PaymentController"
  participant Notify as "EmailSmsService"
  participant DB as "AutoGarageDbContext"
  actor PGW as "Cổng TT (VietQR / VNPay / MoMo)"

  KH->>ChkCtrl: POST /Checkout/Index(CheckoutVM)
  ChkCtrl->>Cart: Get(), Subtotal, Shipping
  alt Giỏ trống hoặc ModelState không hợp lệ
    ChkCtrl-->>Views: Redirect Cart hoặc trả View lỗi
  else Hợp lệ
    ChkCtrl->>DB: Kiểm tra Event coupon (SALE30 / WELCOME10 / SHIPFREE)
    ChkCtrl->>DB: Add(Order + OrderItems), trừ Accessory.Stock, Add(Notification), SaveChanges()
    ChkCtrl->>Cart: Clear()
    ChkCtrl->>Notify: SendEmailAsync & SendSmsOrZaloZnsAsync
    alt Phương thức là COD
      ChkCtrl-->>KH: Redirect /Profile?tab=orders
    else Phương thức là vnpay / momo / qr / bank
      ChkCtrl-->>PayCtrl: Redirect /Payment/Gateway(type="order", code=OrderCode)
      PayCtrl->>DB: Tìm Order theo OrderCode
      DB-->>PayCtrl: Order
      PayCtrl-->>Views: Render Gateway.cshtml + mã VietQR

      PGW->>PayCtrl: POST VnpayIpn / MomoWebhook / VietQrWebhook
      alt VNPay hoặc MoMo có SecretKey & Signature
        PayCtrl->>PayCtrl: ComputeHmacSha512 / ComputeHmacSha256
      end
      alt Chữ ký không hợp lệ
        PayCtrl-->>PGW: Trả RspCode="97" / 401 Invalid signature
      else Chữ ký hợp lệ & giao dịch thành công (00 / 0)
        PayCtrl->>DB: Order.Status="Đã thanh toán", Add(Notification), SaveChanges()
        PayCtrl->>Notify: SendEmailAsync & SendSmsOrZaloZnsAsync
        PayCtrl-->>PGW: JSON xác nhận thành công + transactionRef
      end
    end
  end
```

### 2.3. Activity Diagram

```mermaid
%%{init: {'flowchart': {'rankSpacing': 22, 'nodeSpacing': 18, 'padding': 6}}}%%
flowchart TD
  Start(("Bắt đầu"))
  A1["Vào /Checkout & gửi POST Index"]
  D1{"Giỏ có SP & ModelState hợp lệ?"}
  A2["Quay lại Giỏ hàng hoặc báo lỗi"]
  A3["Áp coupon, lưu Order, trừ Stock"]
  D2{"Thanh toán Online (VNPay/MoMo/QR)?"}
  A4["Chuyển /Profile xem lịch sử đơn"]
  A5["Mở /Payment/Gateway & chờ Webhook"]
  D3{"Chữ ký & kết quả Webhook hợp lệ?"}
  A6["Trả lỗi 97/401 hoặc thất bại"]
  A7["Cập nhật Đã thanh toán & gửi TB"]
  End((("Kết thúc")))

  Start --> A1 --> D1
  D1 -->|"Không"| A2 --> End
  D1 -->|"Có"| A3 --> D2
  D2 -->|"COD"| A4 --> End
  D2 -->|"Online"| A5 --> D3
  D3 -->|"Sai"| A6 --> End
  D3 -->|"Đúng"| A7 --> End
```

### 2.4. Class Diagram

```mermaid
classDiagram
  class CheckoutController {
    -AutoGarageDbContext _db
    -CartService _cart
    -EmailSmsService _notify
    +Index() IActionResult
    +Index(CheckoutVM vm) Task~IActionResult~
  }

  class PaymentController {
    -AutoGarageDbContext _db
    -IConfiguration _config
    -EmailSmsService _notify
    +Gateway(string type, string code) IActionResult
    +VnpayIpn(string vnp_TxnRef, string vnp_ResponseCode, string? vnp_TransactionNo, string? vnp_SecureHash) Task~IActionResult~
    +MomoWebhook(string orderId, int resultCode, string? transId, string? signature) Task~IActionResult~
    +VietQrWebhook(string code, string? bankTransId) Task~IActionResult~
    -ConfirmPaymentInternalAsync(string code, string txRef, string channel) Task~bool~
  }

  class CheckoutVM {
    +string Name
    +string Phone
    +string? Email
    +string Province
    +string District
    +string Address
    +string? Note
    +string Payment
    +string? Coupon
  }

  class CartService {
    +decimal Subtotal
    +decimal Shipping
    +Get() List~CartItem~
    +Clear() void
  }

  class AutoGarageDbContext {
    +DbSet~Order~ Orders
    +DbSet~OrderItem~ OrderItems
    +DbSet~Accessory~ Accessories
    +DbSet~Event~ Events
    +DbSet~Notification~ Notifications
  }

  class Order {
    +int Id
    +string OrderCode
    +int? UserId
    +string RecipientName
    +string RecipientPhone
    +string Payment
    +string Status
    +string? Coupon
    +decimal Subtotal
    +decimal Shipping
    +decimal Discount
    +decimal Total
    +DateTime CreatedAt
    +List~OrderItem~ Items
  }

  class OrderItem {
    +int Id
    +int OrderId
    +int? AccessoryId
    +string Name
    +decimal Price
    +int Qty
  }

  class Accessory {
    +int Id
    +string Name
    +string Price
    +int Stock
    +string Status
  }

  class Event {
    +int Id
    +string Name
    +string Code
    +DateTime EndDate
    +string Status
  }

  CheckoutController --> AutoGarageDbContext : uses
  CheckoutController --> CartService : readsAndClears
  CheckoutController ..> CheckoutVM : receives
  CheckoutController ..> Order : creates
  CheckoutController ..> Event : checksCoupon
  PaymentController --> AutoGarageDbContext : uses
  PaymentController ..> Order : updatesStatus
  Order "1" *-- "0..*" OrderItem : contains
  Accessory "1" --> "0..*" OrderItem : referencedBy
```
