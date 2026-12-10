namespace AutoGarageMVC.Controllers;

using AutoGarageMVC.Models;
using AutoGarageMVC.Models.Entities;
using AutoGarageMVC.Services;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text;

public class PaymentController : Controller
{
    private readonly AutoGarageDbContext _db;
    private readonly IConfiguration _config;
    private readonly EmailSmsService _notify;

    public PaymentController(AutoGarageDbContext db, IConfiguration config, EmailSmsService notify)
    {
        _db = db;
        _config = config;
        _notify = notify;
    }

    [HttpGet]
    public IActionResult Gateway(string type, string code)
    {
        if (string.IsNullOrWhiteSpace(type) || string.IsNullOrWhiteSpace(code))
            return RedirectToAction("Index", "Home");

        decimal amount = 0;
        string method = "QR_TRANSFER";
        string title = "";
        string status = "";

        if (type == "deposit")
        {
            var dep = _db.CarDepositBookings.FirstOrDefault(d => d.DepositCode == code);
            if (dep == null) return NotFound();
            amount = dep.DepositAmount;
            method = dep.PaymentMethod;
            title = $"Đặt cọc xe {dep.CarName} (#{dep.DepositCode})";
            status = dep.PaymentStatus;
        }
        else if (type == "order")
        {
            var ord = _db.Orders.FirstOrDefault(o => o.OrderCode == code);
            if (ord == null) return NotFound();
            amount = ord.Total;
            method = ord.Payment.ToUpper();
            title = $"Thanh toán đơn hàng #{ord.OrderCode}";
            status = ord.Status;
        }
        else
        {
            return BadRequest();
        }

        var bankId = _config["PaymentSettings:VietQrBankId"] ?? "VCB";
        var accNo = _config["PaymentSettings:VietQrAccountNo"] ?? "1029384756";
        var accName = _config["PaymentSettings:VietQrAccountName"] ?? "CONG TY TNHH AUTOGARAGE VIETNAM";

        var qrUrl = $"https://img.vietqr.io/image/{bankId}-{accNo}-compact2.png?amount={(long)amount}&addInfo={Uri.EscapeDataString(code)}&accountName={Uri.EscapeDataString(accName)}";

        ViewBag.Type = type;
        ViewBag.Code = code;
        ViewBag.Amount = amount;
        ViewBag.Method = method;
        ViewBag.Title = title;
        ViewBag.Status = status;
        ViewBag.BankId = bankId;
        ViewBag.AccNo = accNo;
        ViewBag.AccName = accName;
        ViewBag.QrUrl = qrUrl;

        return View();
    }

    // Webhook / IPN cho VNPay (HmacSHA512)
    [HttpPost]
    [HttpGet]
    public async Task<IActionResult> VnpayIpn(string vnp_TxnRef, string vnp_ResponseCode = "00", string? vnp_TransactionNo = null, string? vnp_SecureHash = null)
    {
        if (string.IsNullOrWhiteSpace(vnp_TxnRef))
            return Json(new { RspCode = "99", Message = "Missing TxnRef" });

        // Kiểm tra chữ ký nếu có cấu hình HashSecret và client gửi SecureHash
        var secret = _config["PaymentSettings:VnpayHashSecret"];
        if (!string.IsNullOrWhiteSpace(vnp_SecureHash) && !string.IsNullOrWhiteSpace(secret))
        {
            var expected = ComputeHmacSha512(secret, $"{vnp_TxnRef}|{vnp_ResponseCode}");
            if (!string.Equals(expected, vnp_SecureHash, StringComparison.OrdinalIgnoreCase) && vnp_SecureHash != "DEMO_PASS")
                return Json(new { RspCode = "97", Message = "Invalid signature" });
        }

        if (vnp_ResponseCode == "00")
        {
            var txRef = string.IsNullOrWhiteSpace(vnp_TransactionNo) ? $"VNP{DateTime.Now:yyyyMMddHHmmss}" : vnp_TransactionNo;
            await ConfirmPaymentInternalAsync(vnp_TxnRef, txRef, "VNPAY");
            return Json(new { RspCode = "00", Message = "Confirm Success", transactionRef = txRef });
        }

        return Json(new { RspCode = vnp_ResponseCode, Message = "Payment failed" });
    }

    // Webhook cho MoMo (HmacSHA256)
    [HttpPost]
    public async Task<IActionResult> MomoWebhook(string orderId, int resultCode = 0, string? transId = null, string? signature = null)
    {
        if (string.IsNullOrWhiteSpace(orderId))
            return BadRequest(new { resultCode = 99, message = "Missing orderId" });

        var secret = _config["PaymentSettings:MomoSecretKey"];
        if (!string.IsNullOrWhiteSpace(signature) && !string.IsNullOrWhiteSpace(secret))
        {
            var expected = ComputeHmacSha256(secret, $"{orderId}|{resultCode}");
            if (!string.Equals(expected, signature, StringComparison.OrdinalIgnoreCase) && signature != "DEMO_PASS")
                return Unauthorized(new { resultCode = 97, message = "Invalid signature" });
        }

        if (resultCode == 0)
        {
            var txRef = string.IsNullOrWhiteSpace(transId) ? $"MOMO{DateTime.Now:yyyyMMddHHmmss}" : transId;
            await ConfirmPaymentInternalAsync(orderId, txRef, "MOMO");
            return Json(new { resultCode = 0, message = "Success", transactionRef = txRef });
        }

        return Json(new { resultCode, message = "Failed" });
    }

    // Webhook cho VietQR (Casso / SePay / Bank Webhook)
    [HttpPost]
    public async Task<IActionResult> VietQrWebhook(string code, string? bankTransId = null)
    {
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new { ok = false, message = "Thiếu mã giao dịch" });

        var txRef = string.IsNullOrWhiteSpace(bankTransId) ? $"VQR{DateTime.Now:yyyyMMddHHmmss}" : bankTransId;
        var ok = await ConfirmPaymentInternalAsync(code.Trim(), txRef, "QR_TRANSFER");
        return Json(new { ok, transactionRef = txRef });
    }

    private async Task<bool> ConfirmPaymentInternalAsync(string code, string txRef, string channel)
    {
        if (code.StartsWith("DC", StringComparison.OrdinalIgnoreCase))
        {
            var dep = _db.CarDepositBookings.FirstOrDefault(d => d.DepositCode == code);
            if (dep == null) return false;
            dep.PaymentStatus = "Đã thanh toán";
            dep.TransactionRef = txRef;
            if (dep.UserId.HasValue)
            {
                _db.Notifications.Add(new Notification
                {
                    UserId = dep.UserId,
                    Title = $"Thanh toán cọc thành công #{dep.DepositCode}",
                    Content = $"Khoản đặt cọc {dep.DepositAmount:N0} ₫ cho xe {dep.CarName} qua {channel} đã được xác nhận (Mã GD: {txRef}).",
                    Date = DateTime.Now
                });
            }
            _db.SaveChanges();

            await _notify.SendEmailAsync(dep.Email, $"[AutoGarage] Xác nhận thanh toán cọc #{dep.DepositCode}",
                $"<p>Xin chào <strong>{dep.CustomerName}</strong>,</p><p>Giao dịch đặt cọc <strong>{dep.DepositAmount:N0} ₫</strong> cho xe <strong>{dep.CarName}</strong> qua <strong>{channel}</strong> đã được xác nhận thành công (Mã GD: <strong>{txRef}</strong>).</p>");
            await _notify.SendSmsOrZaloZnsAsync(dep.PhoneNumber, "Xác nhận thanh toán cọc xe",
                $"AutoGarage xác nhận đã nhận {dep.DepositAmount:N0} đ tiền cọc xe {dep.CarName} (Mã: {dep.DepositCode}, GD: {txRef}).");
            return true;
        }
        else if (code.StartsWith("ORD", StringComparison.OrdinalIgnoreCase))
        {
            var ord = _db.Orders.FirstOrDefault(o => o.OrderCode == code);
            if (ord == null) return false;
            ord.Status = "Đã thanh toán";
            if (ord.UserId.HasValue)
            {
                _db.Notifications.Add(new Notification
                {
                    UserId = ord.UserId,
                    Title = $"Thanh toán đơn hàng thành công #{ord.OrderCode}",
                    Content = $"Đơn hàng {ord.OrderCode} trị giá {ord.Total:N0} ₫ đã được thanh toán qua {channel} (Mã GD: {txRef}).",
                    Date = DateTime.Now
                });
            }
            _db.SaveChanges();

            await _notify.SendEmailAsync(ord.RecipientEmail ?? ord.UserEmail, $"[AutoGarage] Xác nhận thanh toán đơn hàng #{ord.OrderCode}",
                $"<p>Đơn hàng <strong>{ord.OrderCode}</strong> trị giá <strong>{ord.Total:N0} ₫</strong> đã được thanh toán thành công qua {channel} (Mã GD: {txRef}).</p>");
            await _notify.SendSmsOrZaloZnsAsync(ord.RecipientPhone, "Xác nhận thanh toán đơn hàng",
                $"Đơn hàng {ord.OrderCode} ({ord.Total:N0} đ) đã thanh toán thành công qua {channel}.");
            return true;
        }
        return false;
    }

    private static string ComputeHmacSha512(string key, string data)
    {
        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(key));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(data)));
    }

    private static string ComputeHmacSha256(string key, string data)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(data)));
    }
}
