using InventoryMvcApp.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;
    public HomeController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        ViewBag.EquipmentCount = await _db.Equipments.CountAsync();
        ViewBag.AvailableUnits = await _db.Equipments.SumAsync(e => (int?)e.AvailableStock) ?? 0;
        ViewBag.UnderRepair    = await _db.Equipments.CountAsync(e => !e.IsOperational);
        ViewBag.ActiveLoans    = await _db.BorrowRecords.CountAsync(r => !r.IsReturned);
        return View();
    }

    public IActionResult Error() => Content("Something went wrong.");
}
