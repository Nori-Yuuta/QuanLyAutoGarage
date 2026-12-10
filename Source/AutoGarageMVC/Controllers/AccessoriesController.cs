namespace AutoGarageMVC.Controllers;

using AutoGarageMVC.Models;
using AutoGarageMVC.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class AccessoriesController : Controller
{
    private readonly AutoGarageDbContext _db;

    public AccessoriesController(AutoGarageDbContext db)
    {
        _db = db;
    }

    public IActionResult Index(string? category, string? search, int page = 1)
    {
        var q = _db.Accessories.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
        {
            q = q.Where(a => a.Category.ToLower() == category.ToLower());
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            q = q.Where(a => a.Name.ToLower().Contains(search.ToLower()) || a.Category.ToLower().Contains(search.ToLower()));
        }

        ViewBag.Category = category;
        ViewBag.Search = search;
        ViewBag.AllCategories = new[] { "Nội thất", "Ngoại thất", "An toàn", "Vận hành" };

        const int pageSize = 12;
        var all = q.ToList();
        var totalPages = Math.Max(1, (int)Math.Ceiling(all.Count / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;

        return View(all.Skip((page - 1) * pageSize).Take(pageSize).ToList());
    }
}
