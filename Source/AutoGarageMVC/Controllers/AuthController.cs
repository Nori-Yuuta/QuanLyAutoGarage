namespace AutoGarageMVC.Controllers;

using AutoGarageMVC.Models;
using AutoGarageMVC.Models.Entities;
using AutoGarageMVC.Models.ViewModels;
using AutoGarageMVC.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

public class AuthController : Controller
{
    private readonly AutoGarageDbContext _db;
    private readonly PasswordHasher _hasher;
    private readonly AuthService _auth;
    private readonly EmailSmsService _notify;
    private readonly IMemoryCache _cache;
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;

    public AuthController(
        AutoGarageDbContext db,
        PasswordHasher hasher,
        AuthService auth,
        EmailSmsService notify,
        IMemoryCache cache,
        IWebHostEnvironment env,
        IConfiguration config)
    {
        _db = db;
        _hasher = hasher;
        _auth = auth;
        _notify = notify;
        _cache = cache;
        _env = env;
        _config = config;
    }

    private bool IsRateLimited(string scope, string key, out int remainingMinutes)
    {
        remainingMinutes = 0;
        var cacheKey = $"rl_{scope}_{key.ToLowerInvariant()}";
        if (_cache.TryGetValue(cacheKey, out int attempts) && attempts >= 5)
        {
            remainingMinutes = 5;
            return true;
        }
        return false;
    }

    private void RecordFailure(string scope, string key)
    {
        var cacheKey = $"rl_{scope}_{key.ToLowerInvariant()}";
        var attempts = _cache.Get<int?>(cacheKey) ?? 0;
        _cache.Set(cacheKey, attempts + 1, TimeSpan.FromMinutes(5));
    }

    private void ClearFailures(string scope, string key)
    {
        _cache.Remove($"rl_{scope}_{key.ToLowerInvariant()}");
    }

    private bool ShouldExposeDemoOtp() =>
        string.IsNullOrWhiteSpace(_config["SmtpSettings:Host"]);

    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginVM vm, string? returnUrl)
    {
        ViewBag.ReturnUrl = returnUrl;
        if (!ModelState.IsValid) return View(vm);

        var normEmail = vm.Email.ToLower().Trim();
        if (IsRateLimited("login", normEmail, out var mins))
        {
            ModelState.AddModelError("", $"Bạn đã nhập sai quá 5 lần. Vui lòng thử lại sau {mins} phút.");
            return View(vm);
        }

        var user = _db.Users.FirstOrDefault(u => u.Email.ToLower() == normEmail);
        if (user == null || !_hasher.Verify(vm.Password, user.PasswordHash))
        {
            RecordFailure("login", normEmail);
            ModelState.AddModelError("", "Email hoặc mật khẩu không chính xác.");
            return View(vm);
        }
        ClearFailures("login", normEmail);

        if (!user.EmailVerified)
        {
            var otp = Random.Shared.Next(100000, 999999).ToString();
            user.EmailOtpCode = otp;
            user.EmailOtpExpiry = DateTime.Now.AddMinutes(10);
            _db.SaveChanges();
            await _notify.SendEmailAsync(user.Email, "[AutoGarage] Mã OTP xác thực tài khoản",
                $"<p>Xin chào <strong>{user.Name}</strong>,</p><p>Mã OTP kích hoạt tài khoản của bạn là: <strong style='font-size:20px'>{otp}</strong> (hiệu lực 10 phút).</p>");
            if (ShouldExposeDemoOtp()) TempData["DemoOtp"] = otp;
            TempData["ToastType"] = "warning";
            TempData["ToastTitle"] = "Chưa xác thực Email";
            TempData["ToastMsg"] = "Vui lòng nhập mã OTP đã gửi tới email để kích hoạt tài khoản.";
            return RedirectToAction("VerifyEmail", new { email = user.Email });
        }

        await _auth.SignInAsync(user, vm.RememberMe);

        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Đăng nhập thành công!";
        TempData["ToastMsg"] = $"Xin chào {user.Name}";

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return user.Role == "admin"
            ? RedirectToAction("Dashboard", "Admin")
            : RedirectToAction("Index", "Profile");
    }

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    public async Task<IActionResult> Register(RegisterVM vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var normalizedEmail = vm.Email.ToLower().Trim();
        if (_db.Users.Any(u => u.Email.ToLower() == normalizedEmail))
        {
            ModelState.AddModelError("Email", "Email đã được đăng ký trong hệ thống.");
            return View(vm);
        }

        var otp = Random.Shared.Next(100000, 999999).ToString();
        var user = new User
        {
            Name = vm.Name.Trim(),
            Email = normalizedEmail,
            Phone = vm.Phone.Trim(),
            PasswordHash = _hasher.Hash(vm.Password),
            Role = "customer",
            EmailVerified = false,
            EmailOtpCode = otp,
            EmailOtpExpiry = DateTime.Now.AddMinutes(10)
        };

        _db.Users.Add(user);
        _db.SaveChanges();

        await _notify.SendEmailAsync(user.Email, "[AutoGarage] Xác thực Email đăng ký",
            $"<p>Xin chào <strong>{user.Name}</strong>,</p><p>Mã OTP xác thực email của bạn là: <strong style='font-size:20px'>{otp}</strong> (hiệu lực 10 phút).</p>");

        if (ShouldExposeDemoOtp()) TempData["DemoOtp"] = otp;
        TempData["ToastType"] = "info";
        TempData["ToastTitle"] = "Kiểm tra Email của bạn";
        TempData["ToastMsg"] = $"Mã OTP 6 số đã được gửi tới {user.Email}.";

        return RedirectToAction("VerifyEmail", new { email = user.Email });
    }

    [HttpGet]
    public IActionResult VerifyEmail(string email)
    {
        var normEmail = (email ?? "").Trim().ToLower();
        var user = _db.Users.FirstOrDefault(u => u.Email.ToLower() == normEmail);
        if (user != null && !user.EmailVerified && ShouldExposeDemoOtp() && !string.IsNullOrWhiteSpace(user.EmailOtpCode))
        {
            ViewBag.DemoOtp = user.EmailOtpCode;
        }
        ViewBag.Email = email;
        ViewBag.SmtpConfigured = !ShouldExposeDemoOtp();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> VerifyEmail(string email, string otpCode)
    {
        var normEmail = (email ?? "").Trim().ToLower();
        if (IsRateLimited("otp_verify", normEmail, out var mins))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Quá số lần thử";
            TempData["ToastMsg"] = $"Bạn đã nhập sai OTP quá 5 lần. Vui lòng thử lại sau {mins} phút.";
            ViewBag.Email = email;
            return View();
        }

        var user = _db.Users.FirstOrDefault(u => u.Email.ToLower() == normEmail);
        if (user == null)
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Lỗi";
            TempData["ToastMsg"] = "Không tìm thấy tài khoản.";
            return RedirectToAction("Register");
        }

        if (user.EmailOtpCode != otpCode?.Trim() || !user.EmailOtpExpiry.HasValue || user.EmailOtpExpiry.Value < DateTime.Now)
        {
            RecordFailure("otp_verify", normEmail);
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "OTP không hợp lệ";
            TempData["ToastMsg"] = "Mã OTP không đúng hoặc đã hết hạn!";
            ViewBag.Email = email;
            ViewBag.SmtpConfigured = !ShouldExposeDemoOtp();
            if (ShouldExposeDemoOtp() && !string.IsNullOrWhiteSpace(user.EmailOtpCode))
                ViewBag.DemoOtp = user.EmailOtpCode;
            return View();
        }
        ClearFailures("otp_verify", normEmail);

        user.EmailVerified = true;
        user.EmailOtpCode = null;
        user.EmailOtpExpiry = null;
        _db.SaveChanges();

        await _auth.SignInAsync(user);
        await _notify.SendEmailAsync(user.Email, "[AutoGarage] Chào mừng thành viên mới",
            $"<p>Xin chào <strong>{user.Name}</strong>, tài khoản AutoGarage của bạn đã được kích hoạt thành công!</p>");

        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Xác thực thành công!";
        TempData["ToastMsg"] = $"Chào mừng {user.Name} đến với AutoGarage.";
        return RedirectToAction("Index", "Profile");
    }

    [HttpPost]
    public async Task<IActionResult> ResendVerifyOtp(string email)
    {
        var normEmail = (email ?? "").Trim().ToLower();
        var user = _db.Users.FirstOrDefault(u => u.Email.ToLower() == normEmail);
        if (user != null)
        {
            var otp = Random.Shared.Next(100000, 999999).ToString();
            user.EmailOtpCode = otp;
            user.EmailOtpExpiry = DateTime.Now.AddMinutes(10);
            _db.SaveChanges();
            await _notify.SendEmailAsync(user.Email, "[AutoGarage] Mã OTP xác thực mới",
                $"<p>Mã OTP mới của bạn là: <strong>{otp}</strong> (hiệu lực 10 phút).</p>");
            if (ShouldExposeDemoOtp()) TempData["DemoOtp"] = otp;
            TempData["ToastType"] = "success";
            TempData["ToastTitle"] = "Đã gửi lại OTP";
            TempData["ToastMsg"] = $"Mã OTP mới đã được gửi tới {user.Email}.";
        }
        return RedirectToAction("VerifyEmail", new { email });
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await _auth.SignOutAsync();
        TempData["ToastType"] = "info";
        TempData["ToastTitle"] = "Đã đăng xuất";
        TempData["ToastMsg"] = "Hẹn gặp lại bạn!";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult ForgotPassword(string? email)
    {
        ViewBag.Email = email;
        return View();
    }

    [IgnoreAntiforgeryToken]
    [HttpPost]
    public async Task<IActionResult> SendResetOtp(string email)
    {
        var normEmail = (email ?? "").Trim().ToLower();
        var user = _db.Users.FirstOrDefault(u => u.Email.ToLower() == normEmail);
        if (user == null)
        {
            return Json(new { ok = false, message = "Email chưa được đăng ký trong hệ thống!" });
        }

        var otp = Random.Shared.Next(100000, 999999).ToString();
        user.ResetOtpCode = otp;
        user.ResetOtpExpiry = DateTime.Now.AddMinutes(10);
        _db.SaveChanges();

        await _notify.SendEmailAsync(user.Email, "[AutoGarage] Mã OTP khôi phục mật khẩu",
            $"<p>Xin chào <strong>{user.Name}</strong>,</p><p>Mã OTP đặt lại mật khẩu của bạn là: <strong style='font-size:20px'>{otp}</strong> (hiệu lực 10 phút).</p>");

        return Json(new
        {
            ok = true,
            message = $"Mã OTP 6 số đã được gửi tới {user.Email}.",
            demoOtp = ShouldExposeDemoOtp() ? otp : null
        });
    }

    [HttpPost]
    public async Task<IActionResult> ForgotPassword(string email, string otpCode, string newPassword, string confirmPassword)
    {
        ViewBag.Email = email;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(otpCode) || string.IsNullOrWhiteSpace(newPassword))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Thiếu thông tin";
            TempData["ToastMsg"] = "Vui lòng nhập đầy đủ Email, mã OTP và Mật khẩu mới.";
            return View();
        }

        var normEmail = email.Trim().ToLower();
        if (IsRateLimited("otp_reset", normEmail, out var mins))
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Quá số lần thử";
            TempData["ToastMsg"] = $"Bạn đã nhập sai OTP quá 5 lần. Vui lòng thử lại sau {mins} phút.";
            return View();
        }

        if (newPassword.Length < 6 || newPassword != confirmPassword)
        {
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Mật khẩu không hợp lệ";
            TempData["ToastMsg"] = "Mật khẩu mới phải từ 6 ký tự và khớp với xác nhận.";
            return View();
        }

        var user = _db.Users.FirstOrDefault(u => u.Email.ToLower() == normEmail);
        if (user == null || user.ResetOtpCode != otpCode.Trim() || !user.ResetOtpExpiry.HasValue || user.ResetOtpExpiry.Value < DateTime.Now)
        {
            RecordFailure("otp_reset", normEmail);
            TempData["ToastType"] = "error";
            TempData["ToastTitle"] = "Mã OTP không hợp lệ";
            TempData["ToastMsg"] = "Email hoặc mã OTP không đúng / đã hết hạn.";
            return View();
        }
        ClearFailures("otp_reset", normEmail);

        user.PasswordHash = _hasher.Hash(newPassword);
        user.ResetOtpCode = null;
        user.ResetOtpExpiry = null;
        _db.SaveChanges();

        await _notify.SendEmailAsync(user.Email, "[AutoGarage] Mật khẩu đã được thay đổi",
            $"<p>Xin chào <strong>{user.Name}</strong>, mật khẩu tài khoản của bạn vừa được đặt lại thành công.</p>");

        TempData["ToastType"] = "success";
        TempData["ToastTitle"] = "Đặt lại mật khẩu thành công!";
        TempData["ToastMsg"] = "Vui lòng đăng nhập lại bằng mật khẩu mới.";
        return RedirectToAction("Login");
    }
}
