using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Servisler;
using VetKlinik.Yardimcilar;

namespace VetKlinik.Areas.Admin.Controllers;

// Klinik ayarları: ad, adres, telefon, açılış ve kapanış saati. Projede tek klinik (tek satır) olduğu için liste yok, yalnızca düzenleme var.
// Açılış/kapanış saati boş randevu saatlerinin hesabında kullanılır (RandevuServisi.UygunSaatlerAsync):
// hekimin çalışma saati ile kliniğin açık olduğu saatlerin kesişimine randevu verilir.
public class KlinikController(ApplicationDbContext db) : AdminController
{
    [HttpGet]
    public async Task<IActionResult> Index() => View(await db.Klinikler.FirstAsync());

    [HttpPost]
    [ValidateAntiForgeryToken]
    // Bind: yalnızca formdaki bu alanlar modele alınır (overposting koruması). Id formdan değil, veritabanından gelir.
    public async Task<IActionResult> Index([Bind("Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik form)
    {
        var klinik = await db.Klinikler.FirstAsync();
        // Kapanış > açılış kuralı modelin kendisinde (Klinik.Validate); bozuksa ModelState geçersizdir.
        if (!ModelState.IsValid)
        {
            form.Id = klinik.Id;
            return View(form);
        }

        klinik.Ad = form.Ad.Trim();
        klinik.Adres = string.IsNullOrWhiteSpace(form.Adres) ? null : form.Adres.Trim();
        klinik.Telefon = string.IsNullOrWhiteSpace(form.Telefon) ? null : form.Telefon.Trim();
        klinik.AcilisSaati = form.AcilisSaati;
        klinik.KapanisSaati = form.KapanisSaati;
        await db.SaveChangesAsync();

        // Var olan randevular silinmez ya da değiştirilmez; yeni saatlerin dışında kalanlar için admin uyarılır.
        var simdi = RandevuServisi.Simdi;
        var aktifler = await db.Randevular
            .Where(r => (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi) && r.BaslangicZamani > simdi)
            .Select(r => new { r.BaslangicZamani, r.BitisZamani })
            .ToListAsync();
        var disaKalan = aktifler.Count(r =>
            TimeOnly.FromDateTime(r.BaslangicZamani) < klinik.AcilisSaati ||
            TimeOnly.FromDateTime(r.BitisZamani) > klinik.KapanisSaati ||
            r.BitisZamani.Date > r.BaslangicZamani.Date);

        TempData["Bilgi"] = $"Klinik ayarları kaydedildi. Randevular artık {Bicim.Saat(klinik.AcilisSaati)}–{Bicim.Saat(klinik.KapanisSaati)} arasında verilir.";
        if (disaKalan > 0)
            TempData["Hata"] = $"Dikkat: yeni saatlerin dışında kalan {disaKalan} aktif randevu var. Bu randevular iptal edilmedi; gerekirse Randevular sayfasından değiştirin.";
        return RedirectToAction(nameof(Index));
    }
}
