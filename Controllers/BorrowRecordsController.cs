using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class BorrowRecordsController : Controller
{
    private readonly AppDbContext _db;
    public BorrowRecordsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var records = await _db.BorrowRecords
            .Include(r => r.Borrower)
            .Include(r => r.Equipment)
            .OrderBy(r => r.IsReturned)
            .ThenByDescending(r => r.BorrowDate)
            .ToListAsync();
        return View(records);
    }

    public async Task<IActionResult> Create(int? equipmentId)
    {
        await LoadLists(equipmentId);
        return View(new BorrowRecord { EquipmentId = equipmentId ?? 0 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BorrowRecord record)
    {
        ModelState.Remove(nameof(BorrowRecord.Borrower));
        ModelState.Remove(nameof(BorrowRecord.Equipment));

        var equipment = await _db.Equipments.FindAsync(record.EquipmentId);
        var borrower  = await _db.Borrowers.FindAsync(record.BorrowerId);

        if (borrower == null)
            ModelState.AddModelError(nameof(record.BorrowerId), "Choose a borrower. Register one first if the list is empty.");
        if (equipment == null)
            ModelState.AddModelError(nameof(record.EquipmentId), "Choose an equipment item.");

        // STOCK VALIDATION RULES
        if (equipment != null)
        {
            if (!equipment.IsOperational)
                ModelState.AddModelError(nameof(record.EquipmentId),
                    $"{equipment.ItemName} is under repair and cannot be borrowed.");
            else if (equipment.AvailableStock < record.Quantity)
                ModelState.AddModelError(nameof(record.Quantity),
                    $"Only {equipment.AvailableStock} unit(s) of {equipment.ItemName} available. You asked for {record.Quantity}.");
        }

        if (!ModelState.IsValid)
        {
            await LoadLists(record.EquipmentId, record.BorrowerId);
            return View(record);
        }

        // Deduct stock + save record together
        equipment.AvailableStock -= record.Quantity;
        record.BorrowDate = DateTime.Now;
        record.IsReturned = false;
        _db.BorrowRecords.Add(record);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{borrower.FullName} borrowed {record.Quantity} x {equipment.ItemName}.";
        return RedirectToAction(nameof(Index));
    }

    // RETURN ITEM: restore stock
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        var record = await _db.BorrowRecords.Include(r => r.Equipment).FirstOrDefaultAsync(r => r.Id == id);
        if (record == null) return NotFound();

        if (record.IsReturned)
        {
            TempData["Error"] = "This item was already returned.";
            return RedirectToAction(nameof(Index));
        }

        record.IsReturned = true;
        record.Equipment.AvailableStock = Math.Min(record.Equipment.TotalQuantity,
                                                   record.Equipment.AvailableStock + record.Quantity);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{record.Quantity} x {record.Equipment.ItemName} returned. Stock restored.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadLists(int? equipmentId = null, int? borrowerId = null)
    {
        var equipments = await _db.Equipments.OrderBy(e => e.ItemName)
            .Select(e => new
            {
                e.Id,
                Label = e.AssetTag + " - " + e.ItemName + " (" + e.AvailableStock + " available" +
                        (e.IsOperational ? "" : ", under repair") + ")"
            }).ToListAsync();

        ViewBag.EquipmentList = new SelectList(equipments, "Id", "Label", equipmentId);
        ViewBag.BorrowerList  = new SelectList(await _db.Borrowers.OrderBy(b => b.FullName).ToListAsync(),
                                               "Id", "FullName", borrowerId);
    }
}
