using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Yardimcilar;

namespace VetKlinik.Controllers;

// Personel tarafı: hastalar (evcil hayvanlar) ve aşı karnesine yazma.
// Admin tüm hayvanları görür; veteriner yalnızca kendisinden randevu almış hayvanları.
[Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
public class HastaController(ApplicationDbContext db, UserManager<Kullanici> userManager) : Controller
{
    // Yetki kuralı tek yerde: bu controller'daki her sorgu buradan başlar.
    private IQueryable<EvcilHayvan> ErisebilecegiHayvanlar()
    {
        if (User.IsInRole(Roller.Admin))
            return db.EvcilHayvanlar;

        var kullaniciId = userManager.GetUserId(User);
        return db.EvcilHayvanlar.Where(e => e.Randevular.Any(r =>
            r.Veteriner!.KullaniciId == kullaniciId
            && r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi));
    }

    // ara: hayvan adı veya sahibinin adı/soyadı içinde geçen metin (büyük/küçük harf duyarsız).
    public async Task<IActionResult> Index(string? ara)
    {
        var sorgu = ErisebilecegiHayvanlar().Include(e => e.Sahip).AsQueryable();
        if (!string.IsNullOrWhiteSpace(ara))
        {
            var desen = $"%{ara.Trim()}%";
            // ILike: PostgreSQL'in büyük/küçük harfe duyarsız LIKE'ı.
            sorgu = sorgu.Where(e => EF.Functions.ILike(e.Ad, desen)
                                  || EF.Functions.ILike(e.Sahip!.Ad, desen)
                                  || EF.Functions.ILike(e.Sahip!.Soyad, desen));
        }
        ViewData["Ara"] = ara;
        return View(await sorgu.OrderBy(e => e.Ad).ToListAsync());
    }

    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await ErisebilecegiHayvanlar()
            .Include(e => e.Sahip)
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan is null)
            return NotFound();
        return View(hayvan);
    }

    [HttpGet]
    public async Task<IActionResult> AsiEkle(int hayvanId)
    {
        var hayvan = await ErisebilecegiHayvanlar().FirstOrDefaultAsync(e => e.Id == hayvanId);
        if (hayvan is null)
            return NotFound();
        ViewData["HayvanAdi"] = hayvan.Ad;
        return View("AsiForm", new AsiKaydi { EvcilHayvanId = hayvanId, YapildigiTarih = Bicim.Bugun });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiEkle(int hayvanId, [Bind("AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi asi)
    {
        var hayvan = await ErisebilecegiHayvanlar().FirstOrDefaultAsync(e => e.Id == hayvanId);
        if (hayvan is null)
            return NotFound();

        asi.EvcilHayvanId = hayvanId;   // hangi hayvana yazılacağı formdan değil adresten gelir
        TarihKontrolu(asi);
        if (!ModelState.IsValid)
        {
            ViewData["HayvanAdi"] = hayvan.Ad;
            return View("AsiForm", asi);
        }

        db.AsiKayitlari.Add(asi);
        await db.SaveChangesAsync();
        TempData["Bilgi"] = $"{asi.AsiAdi} aşısı {hayvan.Ad} adlı hastanın karnesine eklendi.";
        return RedirectToAction(nameof(Detay), new { id = hayvanId });
    }

    [HttpGet]
    public async Task<IActionResult> AsiDuzenle(int id)
    {
        var asi = await ErisebilecegiAsi(id);
        if (asi is null)
            return NotFound();
        ViewData["HayvanAdi"] = asi.EvcilHayvan!.Ad;
        return View("AsiForm", asi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiDuzenle(int id, [Bind("AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi form)
    {
        var asi = await ErisebilecegiAsi(id);
        if (asi is null)
            return NotFound();

        TarihKontrolu(form);
        if (!ModelState.IsValid)
        {
            form.Id = id;
            form.EvcilHayvanId = asi.EvcilHayvanId;
            ViewData["HayvanAdi"] = asi.EvcilHayvan!.Ad;
            return View("AsiForm", form);
        }

        asi.AsiAdi = form.AsiAdi;
        asi.YapildigiTarih = form.YapildigiTarih;
        asi.SonrakiDozTarihi = form.SonrakiDozTarihi;
        await db.SaveChangesAsync();
        TempData["Bilgi"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Detay), new { id = asi.EvcilHayvanId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiSil(int id)
    {
        var asi = await ErisebilecegiAsi(id);
        if (asi is null)
            return NotFound();

        db.AsiKayitlari.Remove(asi);
        await db.SaveChangesAsync();
        TempData["Bilgi"] = $"{asi.AsiAdi} kaydı silindi.";
        return RedirectToAction(nameof(Detay), new { id = asi.EvcilHayvanId });
    }

    // Aşı kaydına erişim, hayvanına erişime bağlıdır.
    private Task<AsiKaydi?> ErisebilecegiAsi(int id)
    {
        var hayvanlar = ErisebilecegiHayvanlar();
        return db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .Where(a => hayvanlar.Any(e => e.Id == a.EvcilHayvanId))
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    private void TarihKontrolu(AsiKaydi asi)
    {
        if (asi.YapildigiTarih > Bicim.Bugun)
            ModelState.AddModelError(nameof(AsiKaydi.YapildigiTarih), "Yapıldığı tarih bugünden sonra olamaz.");
    }
}
