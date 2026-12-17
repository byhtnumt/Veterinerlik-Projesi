using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Servisler;
using VetKlinik.ViewModels;
using VetKlinik.Yardimcilar;

namespace VetKlinik.Controllers;

// Veteriner paneli: onay bekleyen randevular, günlük ajanda, muayeneyi tamamlama.
// Onay/ret/tamamlama kuralları RandevuServisi'nde; burada yalnızca giriş yapan hekimin kimliği verilir.
[Authorize(Roles = Roller.Veteriner)]
public class HekimController(ApplicationDbContext db, UserManager<Kullanici> userManager, RandevuServisi randevular) : Controller
{
    private async Task<int?> HekimId() => await randevular.HekimIdAsync(userManager.GetUserId(User)!);

    public async Task<IActionResult> Index(DateOnly? gun)
    {
        var hekimId = await HekimId();
        if (hekimId is null)
            return View("HekimKaydiYok");

        var secilenGun = gun ?? Bicim.Bugun;
        var simdi = RandevuServisi.Simdi;
        var gunBasi = secilenGun.ToDateTime(TimeOnly.MinValue);

        // Hekimin tüm randevuları için ortak sorgu (hayvan, sahip ve hizmet bilgisiyle).
        var benimkiler = db.Randevular
            .Where(r => r.VeterinerId == hekimId)
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Hizmet);

        var hekim = await db.Veterinerler.Include(v => v.CalismaSaatleri).FirstAsync(v => v.Id == hekimId);
        var model = new HekimPaneliViewModel
        {
            Hekim = hekim,
            Gun = secilenGun,
            GununCalismasi = hekim.CalismaSaatleri.FirstOrDefault(c => c.Gun == secilenGun.DayOfWeek),
            Klinik = await db.Klinikler.FirstAsync(),
            Bekleyenler = await benimkiler
                .Where(r => r.Durum == RandevuDurumu.Bekliyor && r.BaslangicZamani > simdi)
                .OrderBy(r => r.BaslangicZamani).ToListAsync(),
            NotBekleyenler = await benimkiler
                .Where(r => r.Durum == RandevuDurumu.Onaylandi && r.BaslangicZamani <= simdi)
                .OrderBy(r => r.BaslangicZamani).ToListAsync(),
            Ajanda = await benimkiler
                .Where(r => r.BaslangicZamani >= gunBasi && r.BaslangicZamani < gunBasi.AddDays(1)
                         && r.Durum != RandevuDurumu.IptalEdildi)
                .OrderBy(r => r.BaslangicZamani).ToListAsync()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id, DateOnly? gun)
    {
        var hekimId = await HekimId();
        if (hekimId is null) return Forbid();
        Bildir(await randevular.OnaylaAsync(id, hekimId), "Randevu onaylandı.");
        return RedirectToAction(nameof(Index), new { gun });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string? neden, DateOnly? gun)
    {
        var hekimId = await HekimId();
        if (hekimId is null) return Forbid();
        Bildir(await randevular.ReddetAsync(id, hekimId, neden), "Randevu reddedildi; saat boşaldı.");
        return RedirectToAction(nameof(Index), new { gun });
    }

    [HttpGet]
    public async Task<IActionResult> Tamamla(int id)
    {
        var randevu = await HekiminRandevusu(id);
        if (randevu is null) return NotFound();
        if (!RandevuServisi.Tamamlanabilir(randevu))
        {
            TempData["Hata"] = "Yalnızca saati gelmiş onaylı randevular tamamlanabilir.";
            return RedirectToAction(nameof(Index));
        }
        return View(new MuayeneNotuViewModel { Randevu = randevu });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tamamla(int id, MuayeneNotuViewModel model)
    {
        var randevu = await HekiminRandevusu(id);
        if (randevu is null) return NotFound();
        if (!ModelState.IsValid)
        {
            model.Randevu = randevu;
            return View(model);
        }
        var sonuc = await randevular.TamamlaAsync(id, randevu.VeterinerId, model.MuayeneNotu);
        Bildir(sonuc, $"{randevu.EvcilHayvan!.Ad} muayenesi tamamlandı.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<Randevu?> HekiminRandevusu(int id)
    {
        var hekimId = await HekimId();
        return await db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == id && r.VeterinerId == hekimId);
    }

    private void Bildir(IslemSonucu sonuc, string basariMesaji)
    {
        if (sonuc.Basarili) TempData["Bilgi"] = basariMesaji;
        else TempData["Hata"] = sonuc.Hata;
    }
}
