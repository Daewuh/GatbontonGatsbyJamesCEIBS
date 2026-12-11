using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class BorrowersController : Controller
{
    private readonly AppDbContext _db;
    public BorrowersController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var list = await _db.Borrowers.Include(b => b.BorrowRecords).OrderBy(b => b.FullName).ToListAsync();
        return View(list);
    }

    public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Borrower borrower)
    {
        if (!ModelState.IsValid) return View(borrower);
        _db.Borrowers.Add(borrower);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Borrower {borrower.FullName} registered.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var borrower = await _db.Borrowers.FindAsync(id);
        return borrower == null ? NotFound() : View(borrower);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Borrower borrower)
    {
        if (id != borrower.Id) return NotFound();
        if (!ModelState.IsValid) return View(borrower);
        _db.Update(borrower);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Borrower updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var borrower = await _db.Borrowers.Include(b => b.BorrowRecords).FirstOrDefaultAsync(b => b.Id == id);
        return borrower == null ? NotFound() : View(borrower);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var borrower = await _db.Borrowers.Include(b => b.BorrowRecords).FirstOrDefaultAsync(b => b.Id == id);
        if (borrower == null) return NotFound();

        if (borrower.BorrowRecords.Any())
        {
            TempData["Error"] = "This borrower has borrow records and cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        _db.Borrowers.Remove(borrower);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Borrower deleted.";
        return RedirectToAction(nameof(Index));
    }
}
