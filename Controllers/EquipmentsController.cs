using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class EquipmentsController : Controller
{
    private readonly AppDbContext _db;
    public EquipmentsController(AppDbContext db) => _db = db;

    // READ + SEARCH/FILTER (server-side LINQ)
    public async Task<IActionResult> Index(string search, int? categoryId)
    {
        var query = _db.Equipments.Include(e => e.Category).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(e => e.ItemName.ToLower().Contains(term) ||
                                     e.AssetTag.ToLower().Contains(term));
        }

        if (categoryId.HasValue)
            query = query.Where(e => e.CategoryId == categoryId.Value);

        ViewBag.Search = search;
        ViewBag.CategoryId = categoryId;
        ViewBag.Categories = new SelectList(await _db.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", categoryId);

        return View(await query.OrderBy(e => e.AssetTag).ToListAsync());
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var equipment = await _db.Equipments.Include(e => e.Category).FirstOrDefaultAsync(e => e.Id == id);
        return equipment == null ? NotFound() : View(equipment);
    }

    // CREATE
    public async Task<IActionResult> Create()
    {
        await LoadCategories();
        return View(new Equipment());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Equipment equipment)
    {
        await ValidateEquipment(equipment);
        if (!ModelState.IsValid)
        {
            await LoadCategories(equipment.CategoryId);
            return View(equipment);
        }

        _db.Equipments.Add(equipment);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"{equipment.ItemName} ({equipment.AssetTag}) added to inventory.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var equipment = await _db.Equipments.FindAsync(id);
        if (equipment == null) return NotFound();
        await LoadCategories(equipment.CategoryId);
        return View(equipment);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Equipment equipment)
    {
        if (id != equipment.Id) return NotFound();

        await ValidateEquipment(equipment);
        if (!ModelState.IsValid)
        {
            await LoadCategories(equipment.CategoryId);
            return View(equipment);
        }

        _db.Update(equipment);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"{equipment.ItemName} updated.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var equipment = await _db.Equipments.Include(e => e.Category).FirstOrDefaultAsync(e => e.Id == id);
        return equipment == null ? NotFound() : View(equipment);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var equipment = await _db.Equipments.Include(e => e.BorrowRecords).FirstOrDefaultAsync(e => e.Id == id);
        if (equipment == null) return NotFound();

        if (equipment.BorrowRecords.Any())
        {
            TempData["Error"] = "This equipment has borrow history and cannot be deleted. Mark it as under repair instead.";
            return RedirectToAction(nameof(Index));
        }

        _db.Equipments.Remove(equipment);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Equipment deleted.";
        return RedirectToAction(nameof(Index));
    }

    // ---- helpers ----
    private async Task LoadCategories(int? selected = null)
    {
        ViewBag.CategoryList = new SelectList(await _db.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", selected);
    }

    private async Task ValidateEquipment(Equipment e)
    {
        if (e.AvailableStock > e.TotalQuantity)
            ModelState.AddModelError(nameof(e.AvailableStock), "Available stock cannot exceed total quantity.");

        if (!await _db.Categories.AnyAsync(c => c.Id == e.CategoryId))
            ModelState.AddModelError(nameof(e.CategoryId), "Choose a category. Add one first if the list is empty.");

        bool duplicate = await _db.Equipments.AnyAsync(x => x.AssetTag == e.AssetTag && x.Id != e.Id);
        if (duplicate)
            ModelState.AddModelError(nameof(e.AssetTag), "That asset tag is already in use.");
    }
}
