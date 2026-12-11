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
    [HttpGet]
    public async Task<IActionResult> Saatler(int veterinerId, int hizmetId, DateOnly gun)
    {
        var saatler = await randevular.UygunSaatlerAsync(veterinerId, hizmetId, gun);
        return Json(saatler.Select(Bicim.Saat));
    }

    private async Task ListeleriDoldur(RandevuAlViewModel model)
    {
        model.Hayvanlar = await db.EvcilHayvanlar.Where(e => e.SahipId == KullaniciId).OrderBy(e => e.Ad).ToListAsync();
        model.Hizmetler = await db.Hizmetler.Where(h => h.Veterinerler.Any()).OrderBy(h => h.Ad).ToListAsync();
    }
}
