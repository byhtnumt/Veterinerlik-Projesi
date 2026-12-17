using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Servisler;
using VetKlinik.ViewModels;
using VetKlinik.Yardimcilar;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin tüm hekimlerin randevularını görür, onaylar/reddeder, değiştirir ve siler (veterinerId/sahipId: null = hepsi).
public class RandevuController(ApplicationDbContext db, RandevuServisi randevular, VeterinerServisi veterinerler) : AdminController
{
    // Filtreler adres çubuğundan gelir: /Admin/Randevu?veterinerId=1&durum=Bekliyor&baslangic=2026-12-01
    public async Task<IActionResult> Index(int? veterinerId, RandevuDurumu? durum, DateOnly? baslangic, DateOnly? bitis)
    {
        // LINQ sorgusu adım adım kurulur; yalnızca seçilen filtreler eklenir, sorgu ToListAsync'te tek seferde çalışır.
        IQueryable<Randevu> sorgu = db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet);

        if (veterinerId is not null)
            sorgu = sorgu.Where(r => r.VeterinerId == veterinerId);
        if (durum is not null)
            sorgu = sorgu.Where(r => r.Durum == durum);
        if (baslangic is not null)
            sorgu = sorgu.Where(r => r.BaslangicZamani >= baslangic.Value.ToDateTime(TimeOnly.MinValue));
        if (bitis is not null)
            sorgu = sorgu.Where(r => r.BaslangicZamani < bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));

        ViewData["Veterinerler"] = await db.Veterinerler.OrderBy(v => v.Ad).ToListAsync();
        ViewData["VeterinerId"] = veterinerId;
        ViewData["Durum"] = durum;
        ViewData["Baslangic"] = baslangic;
        ViewData["Bitis"] = bitis;
        return View(await sorgu.OrderBy(r => r.BaslangicZamani).Take(200).ToListAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id, string? donus)
    {
        Bildir(await randevular.OnaylaAsync(id, veterinerId: null), "Randevu onaylandı.");
        return GeriDon(donus);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string? neden, string? donus)
    {
        Bildir(await randevular.ReddetAsync(id, veterinerId: null, neden), "Randevu reddedildi.");
        return GeriDon(donus);
    }

    // ---- Değiştirme: hekim, gün, saat. Kurallar RandevuServisi.DegistirAsync'te (sahipId: null = admin). ----
    [HttpGet]
    public async Task<IActionResult> Degistir(int id, string? donus)
    {
        var randevu = await randevular.DegistirilecekRandevuAsync(id, sahipId: null);
        if (randevu is null)
            return NotFound();
        if (!RandevuServisi.AdminDegistirebilir(randevu))
        {
            TempData["Hata"] = "Yalnızca saati gelmemiş, bekleyen veya onaylanmış randevular değiştirilebilir.";
            return GeriDon(donus);
        }
        return DegistirSayfasi(new RandevuDegistirViewModel
        {
            Id = id,
            VeterinerId = randevu.VeterinerId,
            Gun = DateOnly.FromDateTime(randevu.BaslangicZamani),
            Randevu = randevu
        }, donus);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Degistir(int id, RandevuDegistirViewModel model, string? donus)
    {
        var randevu = await randevular.DegistirilecekRandevuAsync(id, sahipId: null);
        if (randevu is null)
            return NotFound();

        if (ModelState.IsValid)
        {
            var sonuc = await randevular.DegistirAsync(id, sahipId: null, model.VeterinerId!.Value, model.Gun!.Value.ToDateTime(model.Saat!.Value));
            if (sonuc.Basarili)
            {
                TempData["Bilgi"] = $"Randevu {Bicim.Tarih(model.Gun.Value)} {Bicim.Saat(model.Saat.Value)} olarak değiştirildi.";
                return GeriDon(donus);
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        model.Randevu = randevu;
        return DegistirSayfasi(model, donus);
    }

    private ViewResult DegistirSayfasi(RandevuDegistirViewModel model, string? donus)
    {
        // Vazgeç ve kaydet sonrası filtreli listeye dönülür; yalnızca kendi sitemizin adresi kabul edilir.
        ViewData["GeriUrl"] = Url.IsLocalUrl(donus) ? donus : Url.Action(nameof(Index));
        ViewData["Donus"] = donus;
        return View(model);
    }

    // ---- Silme: tamamlanmış (muayene notu olan) randevu silinemez. ----
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id, string? donus)
    {
        Bildir(await randevular.SilAsync(id), "Randevu silindi.");
        return GeriDon(donus);
    }

    // ---- Değiştirme sayfasındaki jQuery için JSON uçları (üye tarafındakilerin admin sürümü) ----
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

    [HttpGet]
    public async Task<IActionResult> Saatler(int veterinerId, int hizmetId, DateOnly gun, int? haricRandevuId)
    {
        var saatler = await randevular.UygunSaatlerAsync(veterinerId, hizmetId, gun, haricRandevuId);
        return Json(saatler.Select(Bicim.Saat));
    }

    // Filtreler korunsun diye form, listenin adresini (donus) taşır. Yalnızca kendi sitemizin adresine dönülür.
    private IActionResult GeriDon(string? donus) =>
        Url.IsLocalUrl(donus) ? LocalRedirect(donus) : RedirectToAction(nameof(Index));

    private void Bildir(IslemSonucu sonuc, string basariMesaji)
    {
        if (sonuc.Basarili) TempData["Bilgi"] = basariMesaji;
        else TempData["Hata"] = sonuc.Hata;
    }
}
