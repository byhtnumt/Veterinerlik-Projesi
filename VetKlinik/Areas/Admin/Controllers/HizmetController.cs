using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

public class HizmetController(ApplicationDbContext db) : AdminController
{
    public async Task<IActionResult> Index()
    {
        var hizmetler = await db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        return View(hizmetler);
    }

    [HttpGet]
    public IActionResult Ekle() => View("Form", new Hizmet { SureDakika = 30 });

    // [Bind]: formdan yalnızca bu alanlar alınır (fazladan gönderilen alanlar yok sayılır: overposting koruması).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle([Bind("Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
    {
        if (!ModelState.IsValid)
            return View("Form", hizmet);

        db.Hizmetler.Add(hizmet);
        await db.SaveChangesAsync();
        TempData["Bilgi"] = $"\"{hizmet.Ad}\" eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();
        return View("Form", hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, [Bind("Ad,Aciklama,SureDakika,Ucret")] Hizmet form)
    {
        // Kaydı veritabanından alıp yalnızca formdaki alanları kopyalıyoruz; Id adres çubuğundan gelir.
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            form.Id = id;
            return View("Form", form);
        }

        hizmet.Ad = form.Ad;
        hizmet.Aciklama = form.Aciklama;
        hizmet.SureDakika = form.SureDakika;
        hizmet.Ucret = form.Ucret;
        await db.SaveChangesAsync();

        TempData["Bilgi"] = $"\"{hizmet.Ad}\" güncellendi. Eski randevuların süre ve ücreti değişmez.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        // Veritabanında Restrict kuralı var; kullanıcıya anlaşılır bir mesaj vermek için önce biz kontrol ediyoruz.
        if (await db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = $"\"{hizmet.Ad}\" silinemez: bu hizmete alınmış randevular var.";
            return RedirectToAction(nameof(Index));
        }

        db.Hizmetler.Remove(hizmet);
        await db.SaveChangesAsync();
        TempData["Bilgi"] = $"\"{hizmet.Ad}\" silindi.";
        return RedirectToAction(nameof(Index));
    }
}
