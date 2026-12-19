namespace AutoGarageMVC.Controllers;

using AutoGarageMVC.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class NotificationController : Controller
{
    private readonly AutoGarageDbContext _db;

    public NotificationController(AutoGarageDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public IActionResult GetLatest()
    {
        int? currentUserId = null;
        if (User.Identity?.IsAuthenticated == true)
        {
            var email = User.Identity.Name;
            currentUserId = _db.Users
                .Where(u => u.Email == email)
                .Select(u => (int?)u.Id)
                .FirstOrDefault();
        }

        var items = _db.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == null || (currentUserId != null && n.UserId == currentUserId))
            .OrderByDescending(n => n.Date)
            .ThenByDescending(n => n.Id)
            .Take(30)
            .ToList()
            .Select(n => new
            {
                id = n.Id,
                title = n.Title,
                content = n.Content,
                dateFormatted = n.Date.ToString("dd/MM/yyyy HH:mm"),
                isDirect = n.UserId != null
            });

        return Json(new
        {
            userKey = currentUserId?.ToString() ?? "guest",
            notifications = items
        });
    }

    [IgnoreAntiforgeryToken]
    [HttpPost]
    public IActionResult DeleteForCustomer(int id)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var email = User.Identity.Name;
            var userId = _db.Users
                .Where(u => u.Email == email)
                .Select(u => (int?)u.Id)
                .FirstOrDefault();

            if (userId != null)
            {
                var notif = _db.Notifications.FirstOrDefault(n => n.Id == id && n.UserId == userId);
                if (notif != null)
                {
                    _db.Notifications.Remove(notif);
                    _db.SaveChanges();
                }
            }
        }

        return Json(new { ok = true });
    }
}
