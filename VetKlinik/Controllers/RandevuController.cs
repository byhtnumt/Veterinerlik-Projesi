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

// Üyenin randevuları. Kurallar RandevuServisi'nde; controller yalnızca formu ve sayfaları yönetir.
[Authorize(Roles = Roller.Uye)]
public class RandevuController(ApplicationDbContext db, UserManager<Kullanici> userManager, RandevuServisi randevular, VeterinerServisi veterinerler) : Controller
{
    private string KullaniciId => userManager.GetUserId(User)!;

    public async Task<IActionResult> Index()
    {
        var liste = await randevular.UyeninRandevulari(KullaniciId)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();
        return View(liste);
    }

    // Ana sayfadaki formdan hizmet, gün ve hekim adres çubuğuyla gelebilir: /Randevu/Al?hizmetId=1&gun=2026-12-10
    [HttpGet]
    public async Task<IActionResult> Al(int? hizmetId, DateOnly? gun, int? veterinerId, int? evcilHayvanId)
    {
        var model = new RandevuAlViewModel { HizmetId = hizmetId, Gun = gun, VeterinerId = veterinerId, EvcilHayvanId = evcilHayvanId };
        await ListeleriDoldur(model);
        if (model.Hayvanlar.Count == 0)
        {
            TempData["Hata"] = "Randevu almak için önce evcil hayvanınızı ekleyin.";
            return RedirectToAction("Ekle", "EvcilHayvan");
        }
        if (model.Hayvanlar.Count == 1)
            model.EvcilHayvanId ??= model.Hayvanlar[0].Id;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Al(RandevuAlViewModel model)
    {
        if (ModelState.IsValid)
        {
            var baslangic = model.Gun!.Value.ToDateTime(model.Saat!.Value);
            var sonuc = await randevular.OlusturAsync(KullaniciId, model.EvcilHayvanId!.Value, model.VeterinerId!.Value, model.HizmetId!.Value, baslangic);
            if (sonuc.Basarili)
            {
                TempData["Bilgi"] = $"Randevunuz oluşturuldu: {Bicim.Tarih(model.Gun.Value)} {Bicim.Saat(model.Saat.Value)}. Hekim onaylayana kadar \"Bekliyor\" durumunda.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        await ListeleriDoldur(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await randevular.IptalEtAsync(KullaniciId, id);
        if (sonuc.Basarili)
            TempData["Bilgi"] = "Randevunuz iptal edildi.";
        else
            TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Index));
    }

    // ---- Randevuyu değiştirme (hekim, gün, saat) ----
    // Başkasının randevu id'si yazılırsa servis null döner -> 404 (adres çubuğundan id değiştirmek işe yaramaz).
    [HttpGet]
    public async Task<IActionResult> Degistir(int id)
    {
        var randevu = await randevular.DegistirilecekRandevuAsync(id, KullaniciId);
        if (randevu is null)
            return NotFound();
        if (!RandevuServisi.UyeDegistirebilir(randevu))
        {
            TempData["Hata"] = $"Bu randevu değiştirilemez: randevuya {RandevuServisi.IptalSinirSaat} saatten az kaldı ya da randevu artık aktif değil.";
            return RedirectToAction(nameof(Index));
        }
        return DegistirSayfasi(new RandevuDegistirViewModel
        {
            Id = id,
            VeterinerId = randevu.VeterinerId,
            Gun = DateOnly.FromDateTime(randevu.BaslangicZamani),
            Randevu = randevu
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Degistir(int id, RandevuDegistirViewModel model)
    {
        var randevu = await randevular.DegistirilecekRandevuAsync(id, KullaniciId);
        if (randevu is null)
            return NotFound();

        if (ModelState.IsValid)
        {
            var baslangic = model.Gun!.Value.ToDateTime(model.Saat!.Value);
            var sonuc = await randevular.DegistirAsync(id, KullaniciId, model.VeterinerId!.Value, baslangic);
            if (sonuc.Basarili)
            {
                TempData["Bilgi"] = $"Randevunuz {Bicim.Tarih(model.Gun.Value)} {Bicim.Saat(model.Saat.Value)} olarak değiştirildi. Hekim yeni saati onaylayana kadar \"Bekliyor\" durumunda.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        model.Randevu = randevu;
        return DegistirSayfasi(model);
    }

    private ViewResult DegistirSayfasi(RandevuDegistirViewModel model)
    {
        ViewData["GeriUrl"] = Url.Action(nameof(Index));
        return View("Degistir", model);
    }

    // ---- jQuery'nin çağırdığı JSON uç noktaları (sayfa yenilenmeden listeleri doldurur) ----

    // Seçilen hizmeti veren hekimler.
    [HttpGet]
    public async Task<IActionResult> Hekimler(int hizmetId)
    {
        var hekimler = await veterinerler.Ara(hizmetId: hizmetId)
            .Select(v => new
            {
                id = v.Id,
                ad = ((v.Unvan ?? "") + " " + v.Ad + " " + v.Soyad).Trim(),
                uzmanliklar = v.Uzmanliklar.Select(u => u.Ad).ToList()
            })
            .ToListAsync();
        return Json(hekimler);
    }

    // Seçilen hekim, hizmet ve gün için boş saatler: ["09:00", "09:15", ...]
    // haricRandevuId (değiştirme sayfası): yalnızca bu üyenin kendi randevusuysa dikkate alınır.
    [HttpGet]
    public async Task<IActionResult> Saatler(int veterinerId, int hizmetId, DateOnly gun, int? haricRandevuId)
    {
        if (haricRandevuId is not null && !await randevular.UyeninRandevulari(KullaniciId).AnyAsync(r => r.Id == haricRandevuId))
            haricRandevuId = null;
        var saatler = await randevular.UygunSaatlerAsync(veterinerId, hizmetId, gun, haricRandevuId);
        return Json(saatler.Select(Bicim.Saat));
    }

    private async Task ListeleriDoldur(RandevuAlViewModel model)
    {
        model.Hayvanlar = await db.EvcilHayvanlar.Where(e => e.SahipId == KullaniciId).OrderBy(e => e.Ad).ToListAsync();
        model.Hizmetler = await db.Hizmetler.Where(h => h.Veterinerler.Any()).OrderBy(h => h.Ad).ToListAsync();
    }
}
