using Microsoft.AspNetCore.Mvc;
using VetKlinik.Servisler;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Admin.Controllers;

// Hizmet bazında randevu sayısı ve ciro raporu.
// Hesaplama REST API ile aynı serviste (RaporServisi.HizmetRaporuAsync); controller yalnızca sonucu sayfaya taşır.
// Böylece API'deki ve bu sayfadaki rakamlar her zaman aynıdır.
public class RaporController(RaporServisi raporlar) : AdminController
{
    // GET: tarihler adres çubuğunda durur (/Admin/Rapor?baslangic=2026-12-01&bitis=2026-12-31).
    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? baslangic, DateOnly? bitis)
    {
        // Adres çubuğuna elle bozuk tarih yazılırsa model bağlama başarısız olur; rapor yine de tüm zamanlar için gösterilir.
        string? hata = ModelState.IsValid ? null : "Tarih anlaşılamadı; tüm randevular gösteriliyor.";

        var sonuc = await raporlar.HizmetRaporuAsync(baslangic, bitis);
        return View(new RaporViewModel
        {
            Baslangic = baslangic,
            Bitis = bitis,
            Satirlar = sonuc.Deger ?? [],
            Hata = sonuc.Hata ?? hata
        });
    }
}
