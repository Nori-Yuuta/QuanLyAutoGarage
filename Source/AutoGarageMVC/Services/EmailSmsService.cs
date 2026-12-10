namespace AutoGarageMVC.Services;

using AutoGarageMVC.Models;
using AutoGarageMVC.Models.Entities;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.Json;

public class EmailSmsService
{
    private readonly AutoGarageDbContext _db;
    private readonly IConfiguration _config;
    private readonly ILogger<EmailSmsService> _logger;

    public EmailSmsService(AutoGarageDbContext db, IConfiguration config, ILogger<EmailSmsService> logger)
    {
        _db = db;
        _config = config;
        _logger = logger;
    }

    public async Task<bool> SendEmailAsync(string? toEmail, string subject, string htmlBody)
    {
        if (string.IsNullOrWhiteSpace(toEmail)) return false;

        var host = _config["SmtpSettings:Host"];
        var user = _config["SmtpSettings:Username"];
        var pass = _config["SmtpSettings:Password"];
        var fromEmail = _config["SmtpSettings:FromEmail"] ?? "no-reply@autogarage.vn";
        var fromName = _config["SmtpSettings:FromName"] ?? "AutoGarage Showroom";
        int port = int.TryParse(_config["SmtpSettings:Port"], out var p) ? p : 587;

        string status;
        bool sent = false;

        if (!string.IsNullOrWhiteSpace(host) && !string.IsNullOrWhiteSpace(user) && !string.IsNullOrWhiteSpace(pass))
        {
            try
            {
                using var client = new SmtpClient(host, port)
                {
                    Credentials = new NetworkCredential(user, pass),
                    EnableSsl = true,
                    Timeout = 4000
                };
                var mail = new MailMessage
                {
                    From = new MailAddress(fromEmail, fromName),
                    Subject = subject,
                    Body = htmlBody,
                    IsBodyHtml = true
                };
                mail.To.Add(toEmail.Trim());
                await client.SendMailAsync(mail);
                status = "Đã gửi (SMTP)";
                sent = true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SMTP send failed for {Email}", toEmail);
                status = $"Lỗi SMTP ({ex.Message})";
            }
        }
        else
        {
            status = "Đã ghi nhận (Sandbox - chưa cấu hình SMTP)";
            sent = true;
        }

        _db.NotificationLogs.Add(new NotificationLog
        {
            Channel = "Email",
            Recipient = toEmail.Trim(),
            Subject = subject,
            Message = htmlBody,
            Status = status,
            CreatedAt = DateTime.Now
        });
        await _db.SaveChangesAsync();
        return sent;
    }

    public async Task<bool> SendSmsOrZaloZnsAsync(string? phone, string title, string content)
    {
        if (string.IsNullOrWhiteSpace(phone)) return false;

        var token = _config["ZaloZnsSettings:AccessToken"];
        var templateId = _config["ZaloZnsSettings:TemplateId"];
        var endpoint = _config["ZaloZnsSettings:Endpoint"] ?? "https://business.openapi.zalo.me/message/template";
        string status;
        bool sent = false;

        if (!string.IsNullOrWhiteSpace(token) && !string.IsNullOrWhiteSpace(templateId))
        {
            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
                http.DefaultRequestHeaders.Add("access_token", token);
                var payload = new
                {
                    phone = NormalizeZaloPhone(phone),
                    template_id = templateId,
                    template_data = new { title, content },
                    tracking_id = Guid.NewGuid().ToString("N")[..12]
                };
                var res = await http.PostAsync(endpoint, new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"));
                status = res.IsSuccessStatusCode ? "Đã gửi (Zalo ZNS)" : $"Lỗi Zalo ZNS ({(int)res.StatusCode})";
                sent = res.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Zalo ZNS send failed for {Phone}", phone);
                status = $"Lỗi Zalo ZNS ({ex.Message})";
            }
        }
        else
        {
            status = "Đã ghi nhận SMS/Zalo ZNS (Sandbox)";
            sent = true;
        }

        _db.NotificationLogs.Add(new NotificationLog
        {
            Channel = "Zalo ZNS / SMS",
            Recipient = phone.Trim(),
            Subject = title,
            Message = content,
            Status = status,
            CreatedAt = DateTime.Now
        });
        await _db.SaveChangesAsync();
        return sent;
    }

    private static string NormalizeZaloPhone(string phone)
    {
        var p = new string(phone.Where(char.IsDigit).ToArray());
        if (p.StartsWith("0") && p.Length >= 10) return "84" + p[1..];
        return p;
    }
}
