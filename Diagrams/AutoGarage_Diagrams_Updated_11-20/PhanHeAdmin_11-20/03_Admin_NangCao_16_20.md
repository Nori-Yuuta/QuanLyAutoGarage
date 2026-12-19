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

# TÀI LIỆU THIẾT KẾ SƠ ĐỒ UML — PHÂN HỆ QUẢN TRỊ VIÊN (CHỨC NĂNG #16 – #20)

> **Phạm vi tài liệu:** Tài liệu đặc tả 5 chức năng nâng cao tiếp theo thuộc Phân hệ Quản trị viên (**#16 – #20**) dựa trên mã nguồn thực tế của **AutoGarageMVC** (`AdminController`, `ChatController`, `EmailSmsService`, `AutoGarageDbContext`, `Chart.js` và các Razor Views).

## Bảng Tổng Hợp Chức Năng

| STT | Tên chức năng | Nhóm người dùng | Thành phần mã nguồn chính |
| :---: | :--- | :--- | :--- |
| 16 | Quản lý & Kiểm duyệt Đánh giá khách hàng | Quản trị viên (Admin) | `AdminController` (`Reviews`, `ToggleReview`, `DeleteReview`), `Views/Admin/Reviews.cshtml`, `ProductReview` |
| 17 | Hộp thư Chat trực tuyến 2 chiều thời gian thực | Quản trị viên (Admin), Khách hàng đã đăng nhập | `AdminController` (`Chat`, `GetChatSessions`, `GetSessionMessages`, `SendAdminMessage`), `ChatController`, `Views/Admin/Chat.cshtml`, `_CustomerFloatingWidgets.cshtml`, `ChatMessage`, `User` |
| 18 | Quản lý Tài khoản & Phân quyền người dùng | Quản trị viên (Admin) | `AdminController` (`Users`, `ToggleUserRole`, `DeleteUser`), `Views/Admin/Users.cshtml`, `User`, `ServiceHistoryRecord` |
| 19 | Gửi thông báo tự động Email (SMTP) & SMS / Zalo ZNS + Nhật ký | Hệ thống (`Auth`, `Deposit`, `Checkout`, `Payment`, `Services`, `Admin`) | `EmailSmsService` (`SendEmailAsync`, `SendSmsOrZaloZnsAsync`), `NotificationLog`, `IConfiguration`, `SmtpClient`, `HttpClient` |
| 20 | Biểu đồ thống kê trực quan trên Dashboard | Quản trị viên (Admin) | `AdminController.Dashboard`, `Views/Admin/Dashboard.cshtml`, `Chart.js v4.4.1`, `Order`, `CarDepositBooking`, `CustomerLead` |

---

## 16. Chức năng #16: Quản Lý & Kiểm Duyệt Đánh Giá Khách Hàng

- **Controller / Actions:** `AdminController` (`[Authorize(Roles = "admin")]`): `Reviews()`, `ToggleReview(int id)`, `DeleteReview(int id)`
- **Views / Services / Entities:** `Views/Admin/Reviews.cshtml`, `AutoGarageDbContext`, `ProductReview`.

### 16.1. Use Case Diagram

```mermaid
flowchart LR
  AD["Quản trị viên (Admin)"]

  subgraph SYS["Hệ thống AutoGarageMVC — Kiểm duyệt Đánh giá khách hàng"]
    UC_List(["Xem danh sách đánh giá sản phẩm (Xe / Phụ kiện)"])
    UC_Toggle(["Ẩn hoặc Hiển thị đánh giá (IsApproved)"])
    UC_Del(["Xóa vĩnh viễn đánh giá vi phạm"])
  end

  AD --> UC_List
  AD --> UC_Toggle
  AD --> UC_Del
```

### 16.2. Sequence Diagram

```mermaid
sequenceDiagram
  actor AD as "Quản trị viên"
  participant View as "Views/Admin/Reviews"
  participant Ctrl as "AdminController"
  participant DB as "AutoGarageDbContext"

  AD->>Ctrl: GET /Admin/Reviews
  Ctrl->>DB: ProductReviews.OrderByDescending(CreatedAt).ToList()
  DB-->>Ctrl: List~ProductReview~
  Ctrl-->>View: Render bảng đánh giá & trạng thái IsApproved

  alt Bấm Ẩn / Hiện đánh giá (POST /Admin/ToggleReview)
    AD->>Ctrl: POST /Admin/ToggleReview(id)
    Ctrl->>DB: ProductReviews.Find(id)
    alt Tìm thấy đánh giá
      Ctrl->>DB: r.IsApproved = !r.IsApproved & SaveChanges()
      Ctrl-->>View: Redirect Reviews + Toast "Đã cập nhật"
    else Không tìm thấy
      Ctrl-->>View: Redirect Reviews
    end
  else Bấm Xóa đánh giá (POST /Admin/DeleteReview)
    AD->>Ctrl: Xác nhận & POST /Admin/DeleteReview(id)
    Ctrl->>DB: ProductReviews.Find(id)
    opt Tìm thấy đánh giá
      Ctrl->>DB: Remove(r) & SaveChanges()
    end
    Ctrl-->>View: Redirect Reviews + Toast "Đã xóa"
  end
```

### 16.3. Activity Diagram

```mermaid
%%{init: {'flowchart': {'rankSpacing': 22, 'nodeSpacing': 18, 'padding': 6}}}%%
flowchart TD
  Start(("Bắt đầu"))
  A1["Mở /Admin/Reviews xem DS đánh giá"]
  D1{"Admin chọn thao tác nào?"}
  A2["Gửi POST ToggleReview(id)"]
  A3["Đảo IsApproved & SaveChanges()"]
  A4["Xác nhận & POST DeleteReview(id)"]
  A5["Xóa ProductReview & SaveChanges()"]
  End((("Kết thúc")))

  Start --> A1 --> D1
  D1 -->|"Ẩn / Hiện"| A2 --> A3 --> End
  D1 -->|"Xóa"| A4 --> A5 --> End
```

### 16.4. Class Diagram

```mermaid
classDiagram
  class AdminController {
    -AutoGarageDbContext _db
    +Reviews() IActionResult
    +ToggleReview(int id) IActionResult
    +DeleteReview(int id) IActionResult
  }

  class AutoGarageDbContext {
    +DbSet~ProductReview~ ProductReviews
  }

  class ProductReview {
    +int Id
    +int? UserId
    +string ReviewerName
    +string ItemType
    +int ItemId
    +int Rating
    +string Comment
    +bool IsApproved
    +DateTime CreatedAt
  }

  class User {
    +int Id
    +string Name
    +string Email
  }

  AdminController --> AutoGarageDbContext : uses
  AdminController ..> ProductReview : moderates
  User "0..1" --> "0..*" ProductReview : writes
```

---

## 17. Chức năng #17: Hộp Thư Chat Trực Tuyến 2 Chiều Thời Gian Thực

- **Controller / Actions:**
  - `AdminController` (`[Authorize(Roles = "admin")]`): `Chat()`, `GetChatSessions()`, `GetSessionMessages(string sessionId)`, `SendAdminMessage(string sessionId, string text)`
  - `ChatController`: `GetMessages(string? sessionId)`, `SendMessage(ChatMessageRequest request)`
- **Views / Services / Entities:** `Views/Admin/Chat.cshtml`, `Views/Shared/_CustomerFloatingWidgets.cshtml`, `AutoGarageDbContext`, `ChatMessage`, `User`.

> [!NOTE]
> Cơ chế cập nhật hội thoại "thời gian thực" trong mã nguồn hiện tại được triển khai bằng **AJAX Polling định kỳ** (`setInterval` mỗi `3 giây` ở `Views/Admin/Chat.cshtml` và mỗi `4 giây` ở `_CustomerFloatingWidgets.cshtml`), chưa sử dụng WebSocket / SignalR. Khi khách chọn chế độ `Quản trị viên` (`talkToAdmin = true`) hoặc Admin đã trả lời trong 10 phút gần nhất (`hasRecentAdmin`), `ChatController` sẽ tự động bỏ qua trả lời AI để nhường cho Admin trò chuyện trực tiếp.

### 17.1. Use Case Diagram

```mermaid
flowchart LR
  AD["Quản trị viên (Admin)"]
  KH["Khách hàng đã đăng nhập"]

  subgraph SYS["Hệ thống AutoGarageMVC — Chat trực tuyến 2 chiều"]
    UC_Sessions(["Xem danh sách phiên chat khách hàng"])
    UC_History(["Tải lịch sử hội thoại theo SessionId"])
    UC_AdminSend(["Gửi tin nhắn tư vấn trực tiếp tới khách"])
    UC_CustSend(["Nhắn tin chế độ Quản trị viên (TalkToAdmin)"])
    UC_Poll(["Đồng bộ tin nhắn định kỳ (Polling 3s / 4s)"])
  end

  AD --> UC_Sessions
  AD --> UC_History
  AD --> UC_AdminSend
  KH --> UC_CustSend
  UC_Sessions -.->|"«include»"| UC_Poll
  UC_History -.->|"«include»"| UC_Poll
  UC_CustSend -.->|"«include»"| UC_Poll
```

### 17.2. Sequence Diagram

```mermaid
sequenceDiagram
  actor KH as "Khách hàng"
  participant CustUI as "_CustomerFloatingWidgets"
  participant ChatCtrl as "ChatController"
  participant DB as "AutoGarageDbContext"
  participant AdmCtrl as "AdminController"
  participant AdmUI as "Views/Admin/Chat"
  actor AD as "Quản trị viên"

  KH->>CustUI: Chọn tab "Quản trị viên" & gửi tin nhắn
  CustUI->>ChatCtrl: POST /Chat/SendMessage({ text, talkToAdmin: true })
  ChatCtrl->>DB: Add(ChatMessage: From="customer", SessionId="user_"+Id) & SaveChanges()
  ChatCtrl-->>CustUI: JSON { success: true, talkToAdmin: true }

  loop Mỗi 3 giây trên màn hình Admin
    AdmUI->>AdmCtrl: GET /Admin/GetChatSessions
    AdmCtrl->>DB: GroupBy SessionId & ghép thông tin User
    DB-->>AdmCtrl: Danh sách sessions
    AdmCtrl-->>AdmUI: JSON { sessions }
  end

  AD->>AdmUI: Chọn hội thoại của khách hàng
  AdmUI->>AdmCtrl: GET /Admin/GetSessionMessages(sessionId)
  AdmCtrl->>DB: ChatMessages.Where(SessionId).OrderBy(Time)
  DB-->>AdmCtrl: List~ChatMessage~
  AdmCtrl-->>AdmUI: JSON { messages }

  AD->>AdmUI: Nhập nội dung & gửi phản hồi
  AdmUI->>AdmCtrl: POST /Admin/SendAdminMessage(sessionId, text)
  alt sessionId hoặc text rỗng
    AdmCtrl-->>AdmUI: 400 BadRequest { ok: false }
  else Hợp lệ
    AdmCtrl->>DB: Add(ChatMessage: From="admin") & SaveChanges()
    AdmCtrl-->>AdmUI: JSON { ok: true }
  end

  loop Mỗi 4 giây khi Chatbox khách đang mở
    CustUI->>ChatCtrl: GET /Chat/GetMessages
    ChatCtrl->>DB: Truy vấn ChatMessages theo SessionId / UserId
    ChatCtrl-->>CustUI: Hiển thị tin nhắn mới từ Admin
  end
```

### 17.3. Activity Diagram

```mermaid
%%{init: {'flowchart': {'rankSpacing': 22, 'nodeSpacing': 18, 'padding': 6}}}%%
flowchart TD
  Start(("Bắt đầu"))
  A1["Mở /Admin/Chat & polling danh sách 3s"]
  A2["Chọn một hội thoại khách hàng"]
  A3["Tải & hiển thị lịch sử ChatMessages"]
  D1{"Admin gửi tin nhắn phản hồi?"}
  A4["Kiểm tra sessionId & text khác rỗng"]
  A5["Lưu ChatMessage (From=admin) vào DB"]
  A6["Client khách polling 4s nhận tin mới"]
  End((("Kết thúc")))

  Start --> A1 --> A2 --> A3 --> D1
  D1 -->|"Không"| End
  D1 -->|"Có"| A4 --> A5 --> A6 --> End
```

### 17.4. Class Diagram

```mermaid
classDiagram
  class AdminController {
    -AutoGarageDbContext _db
    +Chat() IActionResult
    +GetChatSessions() IActionResult
    +GetSessionMessages(string sessionId) IActionResult
    +SendAdminMessage(string sessionId, string text) IActionResult
  }

  class ChatController {
    -AutoGarageDbContext _db
    +GetMessages(string? sessionId) IActionResult
    +SendMessage(ChatMessageRequest request) IActionResult
  }

  class ChatMessageRequest {
    +string Text
    +string? SessionId
    +string? Sender
    +bool TalkToAdmin
  }

  class AutoGarageDbContext {
    +DbSet~ChatMessage~ ChatMessages
    +DbSet~User~ Users
  }

  class ChatMessage {
    +int Id
    +string SessionId
    +int? UserId
    +string From
    +string Sender
    +string? SenderEmail
    +string Text
    +DateTime Time
  }

  class User {
    +int Id
    +string Name
    +string Email
    +string Role
  }

  AdminController --> AutoGarageDbContext : uses
  ChatController --> AutoGarageDbContext : uses
  ChatController ..> ChatMessageRequest : receives
  AdminController ..> ChatMessage : readsAndCreates
  ChatController ..> ChatMessage : readsAndCreates
  User "0..1" --> "0..*" ChatMessage : ownsSession
```

---

## 18. Chức năng #18: Quản Lý Tài Khoản & Phân Quyền Người Dùng

- **Controller / Actions:** `AdminController` (`[Authorize(Roles = "admin")]`): `Users(string? search)`, `ToggleUserRole(int id)`, `DeleteUser(int id)`
- **Views / Services / Entities:** `Views/Admin/Users.cshtml`, `AutoGarageDbContext`, `User`, `ServiceHistoryRecord`.

> [!NOTE]
> Trong `DeleteUser(int id)`, hệ thống thực hiện gỡ liên kết `UserId = null` trên các bản ghi `ServiceHistoryRecords` liên quan trước khi xóa `User` (do ràng buộc khóa ngoại `DeleteBehavior.NoAction` trong `AutoGarageDbContext`). Ngoài ra, cả `Users.cshtml` và `AdminController` đều chặn Admin tự đổi quyền hoặc tự xóa chính tài khoản đang đăng nhập (`u.Email != User.Identity?.Name`).

### 18.1. Use Case Diagram

```mermaid
flowchart LR
  AD["Quản trị viên (Admin)"]

  subgraph SYS["Hệ thống AutoGarageMVC — Quản lý Tài khoản & Phân quyền"]
    UC_List(["Xem & tìm kiếm tài khoản (Tên / Email / SĐT)"])
    UC_Role(["Chuyển đổi vai trò Customer ↔ Admin"])
    UC_Del(["Xóa tài khoản người dùng"])
    UC_Guard(["Chặn tự sửa quyền / tự xóa tài khoản đang đăng nhập"])
    UC_Unlink(["Gỡ khóa ngoại ServiceHistoryRecords trước khi xóa"])
  end

  AD --> UC_List
  AD --> UC_Role
  AD --> UC_Del
  UC_Role -.->|"«include»"| UC_Guard
  UC_Del -.->|"«include»"| UC_Guard
  UC_Del -.->|"«include»"| UC_Unlink
```

### 18.2. Sequence Diagram

```mermaid
sequenceDiagram
  actor AD as "Quản trị viên"
  participant View as "Views/Admin/Users"
  participant Ctrl as "AdminController"
  participant DB as "AutoGarageDbContext"

  AD->>Ctrl: GET /Admin/Users(search)
  Ctrl->>DB: Users.AsNoTracking() lọc theo Name / Email / Phone
  DB-->>Ctrl: List~User~ (OrderByDescending CreatedAt)
  Ctrl-->>View: Render bảng tài khoản (ẩn nút thao tác với chính Admin đang đăng nhập)

  alt Đổi vai trò (POST /Admin/ToggleUserRole)
    AD->>Ctrl: Bấm "Đổi quyền" & POST ToggleUserRole(id)
    Ctrl->>DB: Users.Find(id)
    alt u != null và u.Email != User.Identity.Name
      Ctrl->>DB: u.Role = (admin ? customer : admin) & SaveChanges()
      Ctrl-->>View: Redirect Users + Toast "Đã đổi vai trò"
    else Không hợp lệ hoặc chính tài khoản đang đăng nhập
      Ctrl-->>View: Redirect Users
    end
  else Xóa tài khoản (POST /Admin/DeleteUser)
    AD->>Ctrl: Xác nhận & POST DeleteUser(id)
    Ctrl->>DB: Users.Find(id)
    opt u != null và u.Email != User.Identity.Name
      Ctrl->>DB: Tìm ServiceHistoryRecords(UserId == u.Id) & gán UserId = null
      Ctrl->>DB: Users.Remove(u) & SaveChanges()
    end
    Ctrl-->>View: Redirect Users + Toast "Đã xóa tài khoản"
  end
```

### 18.3. Activity Diagram

```mermaid
%%{init: {'flowchart': {'rankSpacing': 22, 'nodeSpacing': 18, 'padding': 6}}}%%
flowchart TD
  Start(("Bắt đầu"))
  A1["Mở /Admin/Users & lọc tài khoản"]
  D1{"Admin chọn thao tác nào?"}
  D2{"Tồn tại User & khác tài khoản hiện tại?"}
  A2["Đổi Role customer ↔ admin & lưu"]
  A3["Gán UserId=null cho Lịch sử BD & xóa User"]
  A4["Bỏ qua & quay lại /Admin/Users"]
  End((("Kết thúc")))

  Start --> A1 --> D1
  D1 -->|"Đổi quyền / Xóa"| D2
  D2 -->|"Không"| A4 --> End
  D2 -->|"Đổi quyền"| A2 --> End
  D2 -->|"Xóa TK"| A3 --> End
```

### 18.4. Class Diagram

```mermaid
classDiagram
  class AdminController {
    -AutoGarageDbContext _db
    +Users(string? search) IActionResult
    +ToggleUserRole(int id) IActionResult
    +DeleteUser(int id) IActionResult
  }

  class AutoGarageDbContext {
    +DbSet~User~ Users
    +DbSet~ServiceHistoryRecord~ ServiceHistoryRecords
  }

  class User {
    +int Id
    +string Name
    +string Email
    +string Phone
    +string Role
    +bool EmailVerified
    +DateTime CreatedAt
  }

  class ServiceHistoryRecord {
    +int Id
    +int? UserId
    +string LicensePlate
    +string CustomerName
  }

  AdminController --> AutoGarageDbContext : uses
  AdminController ..> User : managesRoleAndDelete
  AdminController ..> ServiceHistoryRecord : unlinksUserId
  User "0..1" --> "0..*" ServiceHistoryRecord : referencedBy
```

---

## 19. Chức năng #19: Gửi Thông Báo Tự Động Email (SMTP) & SMS / Zalo ZNS + Nhật Ký `NotificationLogs`

- **Controller / Actions:** Được gọi từ các Controller (`AuthController`, `DepositController`, `CheckoutController`, `PaymentController`, `ServicesController`, `AdminController`) thông qua DI `EmailSmsService`.
- **Views / Services / Entities:** `Services/EmailSmsService.cs` (`SendEmailAsync`, `SendSmsOrZaloZnsAsync`, `NormalizeZaloPhone`), `appsettings.json` (`SmtpSettings`, `ZaloZnsSettings`), `AutoGarageDbContext`, `NotificationLog`.

> [!NOTE]
> Trong mã nguồn hiện tại, `EmailSmsService` luôn tự động ghi nhận mọi lượt gửi (kể cả thành công, lỗi hoặc chạy Sandbox khi `SmtpSettings` / `ZaloZnsSettings` chưa cấu hình trong `appsettings.json`) vào bảng `NotificationLogs`. Tuy nhiên, trong `AdminController` và `Views/Admin/` hiện **chưa có màn hình giao diện riêng** để Admin xem bảng `NotificationLogs`.

### 19.1. Use Case Diagram

```mermaid
flowchart LR
  SYS_CALL["Các Controller nghiệp vụ (Auth / Deposit / Checkout / Payment / Services / Admin)"]
  EXT_SMTP["SMTP Server / Zalo ZNS OpenAPI"]

  subgraph SYS["Hệ thống AutoGarageMVC — Dịch vụ Thông báo & Nhật ký"]
    UC_Email(["Gửi thông báo Email HTML (OTP, đơn hàng, đặt cọc, định giá)"])
    UC_Zalo(["Gửi tin nhắn SMS / Zalo ZNS (chuẩn hóa SĐT 84xxx)"])
    UC_Sandbox(["Ghi nhận chế độ Sandbox nếu chưa cấu hình khóa API"])
    UC_Log(["Lưu nhật ký vào bảng NotificationLogs"])
  end

  SYS_CALL --> UC_Email
  SYS_CALL --> UC_Zalo
  UC_Email -.->|"«extend»"| EXT_SMTP
  UC_Email -.->|"«extend»"| UC_Sandbox
  UC_Email -.->|"«include»"| UC_Log
  UC_Zalo -.->|"«extend»"| EXT_SMTP
  UC_Zalo -.->|"«extend»"| UC_Sandbox
  UC_Zalo -.->|"«include»"| UC_Log
```

### 19.2. Sequence Diagram

```mermaid
sequenceDiagram
  participant Caller as "Controller nghiệp vụ"
  participant Svc as "EmailSmsService"
  participant Cfg as "IConfiguration"
  participant Ext as "SmtpClient / Zalo ZNS API"
  participant DB as "AutoGarageDbContext"

  alt Gửi Email (SendEmailAsync)
    Caller->>Svc: SendEmailAsync(toEmail, subject, htmlBody)
    alt toEmail rỗng
      Svc-->>Caller: return false
    else toEmail hợp lệ
      Svc->>Cfg: Đọc SmtpSettings (Host, Port, Username, Password)
      alt Có đủ cấu hình SMTP
        Svc->>Ext: SmtpClient.SendMailAsync(MailMessage)
        Ext-->>Svc: Thành công hoặc Exception -> gán status
      else Chưa cấu hình SMTP
        Svc->>Svc: status = "Đã ghi nhận (Sandbox - chưa cấu hình SMTP)"
      end
      Svc->>DB: Add(NotificationLog: Channel="Email") & SaveChangesAsync()
      Svc-->>Caller: return sent (bool)
    end
  else Gửi SMS / Zalo ZNS (SendSmsOrZaloZnsAsync)
    Caller->>Svc: SendSmsOrZaloZnsAsync(phone, title, content)
    alt phone rỗng
      Svc-->>Caller: return false
    else phone hợp lệ
      Svc->>Cfg: Đọc ZaloZnsSettings (AccessToken, TemplateId, Endpoint)
      alt Có đủ AccessToken & TemplateId
        Svc->>Svc: NormalizeZaloPhone(phone) -> 84xxx
        Svc->>Ext: HttpClient.PostAsync(endpoint, JSON payload)
        Ext-->>Svc: HttpResponseMessage -> gán status
      else Chưa cấu hình Zalo ZNS
        Svc->>Svc: status = "Đã ghi nhận SMS/Zalo ZNS (Sandbox)"
      end
      Svc->>DB: Add(NotificationLog: Channel="Zalo ZNS / SMS") & SaveChangesAsync()
      Svc-->>Caller: return sent (bool)
    end
  end
```

### 19.3. Activity Diagram

```mermaid
%%{init: {'flowchart': {'rankSpacing': 22, 'nodeSpacing': 18, 'padding': 6}}}%%
flowchart TD
  Start(("Bắt đầu"))
  A1["Controller gọi EmailSmsService"]
  D1{"Địa chỉ Email / SĐT hợp lệ?"}
  A2["Trả về false & dừng gửi"]
  D2{"Đã cấu hình SMTP / Zalo ZNS?"}
  A3["Gọi SmtpClient hoặc Zalo OpenAPI"]
  A4["Ghi nhận trạng thái chế độ Sandbox"]
  A5["Lưu NotificationLog vào DB & trả kết quả"]
  End((("Kết thúc")))

  Start --> A1 --> D1
  D1 -->|"Rỗng"| A2 --> End
  D1 -->|"Hợp lệ"| D2
  D2 -->|"Có"| A3 --> A5 --> End
  D2 -->|"Chưa"| A4 --> A5 --> End
```

### 19.4. Class Diagram

```mermaid
classDiagram
  class EmailSmsService {
    -AutoGarageDbContext _db
    -IConfiguration _config
    -ILogger~EmailSmsService~ _logger
    +SendEmailAsync(string? toEmail, string subject, string htmlBody) Task~bool~
    +SendSmsOrZaloZnsAsync(string? phone, string title, string content) Task~bool~
    -NormalizeZaloPhone(string phone) string
  }

  class AutoGarageDbContext {
    +DbSet~NotificationLog~ NotificationLogs
  }

  class NotificationLog {
    +int Id
    +string Channel
    +string Recipient
    +string Subject
    +string Message
    +string Status
    +DateTime CreatedAt
  }

  class IConfiguration {
    <<interface>>
    +Item(string key) string?
  }

  EmailSmsService --> AutoGarageDbContext : persistsLogs
  EmailSmsService --> IConfiguration : readsSettings
  EmailSmsService ..> NotificationLog : creates
```

---

## 20. Chức năng #20: Biểu Đồ Thống Kê Trực Quan Trên Dashboard

- **Controller / Actions:** `AdminController` (`[Authorize(Roles = "admin")]`): `Dashboard()`
- **Views / Services / Entities:** `Views/Admin/Dashboard.cshtml`, thư viện `Chart.js v4.4.1`, `AutoGarageDbContext`, `Order`, `CarDepositBooking`, `CustomerLead`, `Car`, `Accessory`.

### 20.1. Use Case Diagram

```mermaid
flowchart LR
  AD["Quản trị viên (Admin)"]

  subgraph SYS["Hệ thống AutoGarageMVC — Biểu đồ thống kê Dashboard"]
    UC_View(["Xem Dashboard tổng quan hệ thống"])
    UC_KPI(["Xem 6 thẻ KPI & Top 8 đơn hàng gần đây"])
    UC_RevChart(["Xem biểu đồ cột Doanh thu & Đặt cọc 7 ngày gần nhất"])
    UC_LeadChart(["Xem biểu đồ tròn Tỷ lệ chuyển đổi Lead CRM"])
    UC_Render(["Serialize JSON & vẽ biểu đồ bằng Chart.js"])
  end

  AD --> UC_View
  UC_View -.->|"«include»"| UC_KPI
  UC_View -.->|"«include»"| UC_RevChart
  UC_View -.->|"«include»"| UC_LeadChart
  UC_RevChart -.->|"«include»"| UC_Render
  UC_LeadChart -.->|"«include»"| UC_Render
```

### 20.2. Sequence Diagram

```mermaid
sequenceDiagram
  actor AD as "Quản trị viên"
  participant View as "Views/Admin/Dashboard"
  participant Ctrl as "AdminController"
  participant DB as "AutoGarageDbContext"
  participant Chart as "Chart.js v4.4.1"

  AD->>Ctrl: GET /Admin/Dashboard
  Ctrl->>DB: Tính các KPI (Orders, Cars, Accessories, CarDepositBookings, CustomerLeads) & Top 8 Orders
  Ctrl->>DB: Lấy Orders (Status != "Đã hủy") & CarDepositBookings (không hủy/hoàn cọc) trong 7 ngày gần nhất
  Ctrl->>Ctrl: Vòng lặp 7 ngày tạo ChartLabels, ChartOrderRevenue, ChartDepositRevenue
  Ctrl->>DB: CustomerLeads.GroupBy(Stage).Select(Stage, Count)
  DB-->>Ctrl: Số liệu tổng hợp & chuỗi dữ liệu biểu đồ
  Ctrl-->>View: Truyền qua ViewBag & render Dashboard.cshtml

  View->>View: JsonSerializer.Serialize dữ liệu ViewBag sang mảng JS
  alt Dữ liệu Lead rỗng
    View->>Chart: Vẽ Doughnut fallback ['Chưa có Lead']
  else Có dữ liệu
    View->>Chart: Khởi tạo Bar chart (revenueChart) & Doughnut chart (leadChart)
  end
  Chart-->>AD: Hiển thị biểu đồ trực quan tương tác
```

### 20.3. Activity Diagram

```mermaid
%%{init: {'flowchart': {'rankSpacing': 22, 'nodeSpacing': 18, 'padding': 6}}}%%
flowchart TD
  Start(("Bắt đầu"))
  A1["Admin truy cập /Admin/Dashboard"]
  A2["Tính 6 thẻ KPI & Top 8 đơn gần đây"]
  A3["Tổng hợp doanh thu & đặt cọc 7 ngày"]
  A4["Nhóm CustomerLeads theo Stage"]
  D1{"Thư viện Chart.js sẵn sàng?"}
  A5["Vẽ Bar chart & Doughnut chart"]
  A6["Chỉ hiển thị thẻ KPI & bảng đơn"]
  End((("Kết thúc")))

  Start --> A1 --> A2 --> A3 --> A4 --> D1
  D1 -->|"Có"| A5 --> End
  D1 -->|"Không"| A6 --> End
```

### 20.4. Class Diagram

```mermaid
classDiagram
  class AdminController {
    -AutoGarageDbContext _db
    +Dashboard() IActionResult
  }

  class AutoGarageDbContext {
    +DbSet~Order~ Orders
    +DbSet~CarDepositBooking~ CarDepositBookings
    +DbSet~CustomerLead~ CustomerLeads
    +DbSet~Car~ Cars
    +DbSet~Accessory~ Accessories
  }

  class DashboardView {
    +decimal ViewBag_Revenue
    +decimal ViewBag_DepositTotal
    +int ViewBag_LeadCount
    +List~string~ ViewBag_ChartLabels
    +List~decimal~ ViewBag_ChartOrderRevenue
    +List~decimal~ ViewBag_ChartDepositRevenue
    +List~string~ ViewBag_LeadStageLabels
    +List~int~ ViewBag_LeadStageCounts
  }

  class Order {
    +int Id
    +string Status
    +decimal Total
    +DateTime CreatedAt
  }

  class CarDepositBooking {
    +int Id
    +string PaymentStatus
    +decimal DepositAmount
    +DateTime CreatedAt
  }

  class CustomerLead {
    +int Id
    +string Stage
  }

  AdminController --> AutoGarageDbContext : aggregates
  AdminController ..> DashboardView : passesViewBag
  AutoGarageDbContext ..> Order : sums7Days
  AutoGarageDbContext ..> CarDepositBooking : sums7Days
  AutoGarageDbContext ..> CustomerLead : groupsByStage
```
