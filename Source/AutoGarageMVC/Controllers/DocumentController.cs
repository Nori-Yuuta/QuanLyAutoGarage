namespace AutoGarageMVC.Controllers;

using AutoGarageMVC.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Authorize]
public class DocumentController : Controller
{
    private readonly AutoGarageDbContext _db;

    public DocumentController(AutoGarageDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public IActionResult OrderInvoice(int id)
    {
        var order = _db.Orders.Include(o => o.Items).FirstOrDefault(o => o.Id == id);
        if (order == null) return NotFound();

        if (!User.IsInRole("admin") && !string.Equals(order.UserEmail, User.Identity?.Name, StringComparison.OrdinalIgnoreCase))
            return Forbid();

        return View(order);
    }

    [HttpGet]
    public IActionResult DepositContract(int id)
    {
        var dep = _db.CarDepositBookings.Include(d => d.Car).FirstOrDefault(d => d.Id == id);
        if (dep == null) return NotFound();

        if (!User.IsInRole("admin") && !string.Equals(dep.Email, User.Identity?.Name, StringComparison.OrdinalIgnoreCase))
        {
            var u = _db.Users.FirstOrDefault(x => x.Email == User.Identity!.Name);
            if (u == null || dep.UserId != u.Id) return Forbid();
        }

        var assignedUnit = _db.VehicleUnits.FirstOrDefault(v => v.CarDepositBookingId == dep.Id)
            ?? (dep.CarId.HasValue ? _db.VehicleUnits.FirstOrDefault(v => v.CarId == dep.CarId.Value && v.Status == "Sẵn sàng giao") : null);

        ViewBag.AssignedUnit = assignedUnit;
        return View(dep);
    }
}
