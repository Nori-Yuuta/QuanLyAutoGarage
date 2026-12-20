namespace AutoGarageMVC.Controllers;

using AutoGarageMVC.Models;
using AutoGarageMVC.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

public class HomeController : Controller
{
    private readonly AutoGarageDbContext _db;

    public HomeController(AutoGarageDbContext db)
    {
        _db = db;
    }

    public IActionResult Index()
    {
        ViewBag.Cars = _db.Cars
            .AsNoTracking()
            .OrderByDescending(c => c.Id)
            .Take(3)
            .Select(c => new Car
            {
                Id = c.Id,
                Name = c.Name,
                Brand = c.Brand,
                Price = c.Price,
                ImageUrl = c.ImageUrl,
                Year = c.Year,
                Fuel = c.Fuel,
                Transmission = c.Transmission,
                Seats = c.Seats,
                Status = c.Status
            })
            .ToList();
        ViewBag.Accessories = new List<Accessory>();
        ViewBag.ActiveEvents = _db.Events
            .AsNoTracking()
            .Where(e => e.Status == "Đang diễn ra")
            .ToList();
        ViewBag.LatestNews = _db.News
            .AsNoTracking()
            .OrderByDescending(n => n.CreatedAt)
            .Take(3)
            .Select(n => new News
            {
                Id = n.Id,
                Title = n.Title,
                Summary = n.Summary,
                ImageUrl = n.ImageUrl,
                Category = n.Category,
                CreatedAt = n.CreatedAt
            })
            .ToList();
        return View();
    }

    public IActionResult About()
    {
        ViewBag.Title = "Giới Thiệu";
        return View();
    }

    public IActionResult News(string? category, string? search)
    {
        ViewBag.Title = "Bản Tin & Kiến Thức Ô Tô";
        ViewBag.SelectedCategory = category;
        ViewBag.Search = search;

        var query = _db.News.Include(n => n.Author).AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(n => n.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(n => n.Title.ToLower().Contains(s) || n.Summary.ToLower().Contains(s));
        }

        var newsList = query.OrderByDescending(n => n.CreatedAt).ToList();
        return View(newsList);
    }

    public IActionResult NewsDetail(int id)
    {
        var news = _db.News.Include(n => n.Author).FirstOrDefault(n => n.Id == id);
        if (news == null)
        {
            return NotFound();
        }

        // Tăng lượt xem nguyên tử (tối đa 1 lần / phiên cho mỗi bài viết để tránh F5 bơm view ảo)
        var viewKey = $"viewed_news_{id}";
        if (HttpContext.Session.GetString(viewKey) != "1")
        {
            _db.News.Where(n => n.Id == id)
                .ExecuteUpdate(s => s.SetProperty(n => n.Views, n => n.Views + 1));
            news.Views += 1;
            HttpContext.Session.SetString(viewKey, "1");
        }

        ViewBag.Title = news.Title;
        ViewBag.RelatedNews = _db.News
            .AsNoTracking()
            .Where(n => n.Id != id)
            .OrderByDescending(n => n.CreatedAt)
            .Take(3)
            .ToList();

        return View(news);
    }

    [HttpGet]
    public IActionResult GetNewsViews(int id)
    {
        var views = _db.News.AsNoTracking()
            .Where(n => n.Id == id)
            .Select(n => (int?)n.Views)
            .FirstOrDefault();
        if (!views.HasValue) return NotFound();
        return Json(new { id, views = views.Value });
    }

    [HttpGet]
    public IActionResult GetAllNewsViews()
    {
        var items = _db.News.AsNoTracking()
            .Select(n => new { id = n.Id, views = n.Views })
            .ToList();
        return Json(new { items });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    public IActionResult StatusCode(int code)
    {
        ViewBag.StatusCode = code;
        Response.StatusCode = code;
        return View("NotFound");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
