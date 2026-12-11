using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;
using VetKlinik.Servisler;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Üyenin kendi evcil hayvanları. Sahiplik kuralı EvcilHayvanServisi'nde: her sorgu giriş yapan kullanıcının
// Id'siyle filtrelenir, adres çubuğunda id değiştirilse bile başkasının hayvanı bulunamaz (404).
[Authorize(Roles = Roller.Uye)]
public class EvcilHayvanController(UserManager<Kullanici> userManager, EvcilHayvanServisi hayvanlar, FotografServisi fotograflar) : Controller
{
    private string KullaniciId => userManager.GetUserId(User)!;

    public async Task<IActionResult> Index()
    {
        var liste = await hayvanlar.SahibininHayvanlari(KullaniciId)
            .Include(e => e.AsiKayitlari)
            .OrderBy(e => e.Ad)
            .ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await hayvanlar.SahibininHayvanlari(KullaniciId)
            .Include(e => e.AsiKayitlari)
            .Include(e => e.Randevular).ThenInclude(r => r.Hizmet)
            .Include(e => e.Randevular).ThenInclude(r => r.Veteriner)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan is null)
            return NotFound();
        return View(hayvan);
    }

    [HttpGet]
    public IActionResult Ekle() => View("Form", new EvcilHayvanFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(EvcilHayvanFormViewModel model)
    {
        model.Id = null;
        if (!ModelState.IsValid)
            return View("Form", model);

        string? fotografYolu = null;
        if (model.Fotograf is not null)
        {
            var (yol, hata) = await fotograflar.KaydetAsync(model.Fotograf);
            if (hata is not null)
            {
                ModelState.AddModelError(nameof(model.Fotograf), hata);
                return View("Form", model);
            }
            fotografYolu = yol;
        }

        var hayvan = await hayvanlar.EkleAsync(KullaniciId, model.Bilgi(), fotografYolu);
        TempData["Bilgi"] = $"{hayvan.Ad} eklendi.";
        return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await hayvanlar.BulAsync(KullaniciId, id);
        if (hayvan is null)
            return NotFound();

        return View("Form", new EvcilHayvanFormViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            MevcutFotografYolu = hayvan.FotografYolu
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvanFormViewModel model)
    {
        var hayvan = await hayvanlar.BulAsync(KullaniciId, id);
        if (hayvan is null)
            return NotFound();

        model.Id = id;
        model.MevcutFotografYolu = hayvan.FotografYolu;
        if (!ModelState.IsValid)
            return View("Form", model);

        // Yeni fotoğraf yüklendiyse kaydet ve eskisini sil; "kaldır" işaretliyse yalnızca sil.
        if (model.Fotograf is not null)
        {
            var (yol, hata) = await fotograflar.KaydetAsync(model.Fotograf);
            if (hata is not null)
            {
                ModelState.AddModelError(nameof(model.Fotograf), hata);
                return View("Form", model);
            }
            fotograflar.Sil(hayvan.FotografYolu);
            hayvan.FotografYolu = yol;
        }
        else if (model.FotografiKaldir)
        {
            fotograflar.Sil(hayvan.FotografYolu);
            hayvan.FotografYolu = null;
        }

        await hayvanlar.GuncelleAsync(hayvan, model.Bilgi());
        TempData["Bilgi"] = $"{hayvan.Ad} güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await hayvanlar.SilAsync(KullaniciId, id);
        if (sonuc.Tur == SonucTuru.Bulunamadi)
            return NotFound();
        if (!sonuc.Basarili)
        {
            TempData["Hata"] = sonuc.Hata;
            return RedirectToAction(nameof(Detay), new { id });
        }
        TempData["Bilgi"] = "Evcil hayvan silindi.";
        return RedirectToAction(nameof(Index));
    }
}
