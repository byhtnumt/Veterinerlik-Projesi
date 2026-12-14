using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Servisler;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin tüm hekimlerin randevularını görür ve onaylar/reddeder (veterinerId: null = her hekim).
public class RandevuController(ApplicationDbContext db, RandevuServisi randevular) : AdminController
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

    // Filtreler korunsun diye form, listenin adresini (donus) taşır. Yalnızca kendi sitemizin adresine dönülür.
    private IActionResult GeriDon(string? donus) =>
        Url.IsLocalUrl(donus) ? LocalRedirect(donus) : RedirectToAction(nameof(Index));

    private void Bildir(IslemSonucu sonuc, string basariMesaji)
    {
        if (sonuc.Basarili) TempData["Bilgi"] = basariMesaji;
        else TempData["Hata"] = sonuc.Hata;
    }
}
