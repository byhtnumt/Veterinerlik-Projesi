using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

public class UzmanlikController(ApplicationDbContext db) : AdminController
{
    public async Task<IActionResult> Index()
    {
        // Her uzmanlığın kaç hekimde olduğunu da gösteriyoruz.
        var uzmanliklar = await db.Uzmanliklar
            .Include(u => u.Veterinerler)
            .OrderBy(u => u.Ad)
            .ToListAsync();
        return View(uzmanliklar);
    }

    [HttpGet]
    public IActionResult Ekle() => View("Form", new Uzmanlik());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle([Bind("Ad")] Uzmanlik uzmanlik)
    {
        if (await db.Uzmanliklar.AnyAsync(u => u.Ad == uzmanlik.Ad))
            ModelState.AddModelError(nameof(Uzmanlik.Ad), "Bu uzmanlık alanı zaten var.");
        if (!ModelState.IsValid)
            return View("Form", uzmanlik);

        db.Uzmanliklar.Add(uzmanlik);
        await db.SaveChangesAsync();
        TempData["Bilgi"] = $"\"{uzmanlik.Ad}\" eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var uzmanlik = await db.Uzmanliklar.FindAsync(id);
        if (uzmanlik is null)
            return NotFound();
        return View("Form", uzmanlik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, [Bind("Ad")] Uzmanlik form)
    {
        var uzmanlik = await db.Uzmanliklar.FindAsync(id);
        if (uzmanlik is null)
            return NotFound();

        if (await db.Uzmanliklar.AnyAsync(u => u.Ad == form.Ad && u.Id != id))
            ModelState.AddModelError(nameof(Uzmanlik.Ad), "Bu uzmanlık alanı zaten var.");
        if (!ModelState.IsValid)
        {
            form.Id = id;
            return View("Form", form);
        }

        uzmanlik.Ad = form.Ad;
        await db.SaveChangesAsync();
        TempData["Bilgi"] = $"\"{uzmanlik.Ad}\" güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // Uzmanlık silinince hekimlerle bağlantısı (ara tablo satırları) da silinir; hekimler kalır.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var uzmanlik = await db.Uzmanliklar.FindAsync(id);
        if (uzmanlik is null)
            return NotFound();

        db.Uzmanliklar.Remove(uzmanlik);
        await db.SaveChangesAsync();
        TempData["Bilgi"] = $"\"{uzmanlik.Ad}\" silindi.";
        return RedirectToAction(nameof(Index));
    }
}
