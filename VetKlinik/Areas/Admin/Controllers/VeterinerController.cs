using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;
using VetKlinik.Yardimcilar;

namespace VetKlinik.Areas.Admin.Controllers;

public class VeterinerController(ApplicationDbContext db, UserManager<Kullanici> userManager) : AdminController
{
    public async Task<IActionResult> Index()
    {
        var veterinerler = await db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.CalismaSaatleri)
            .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
            .ToListAsync();
        return View(veterinerler);
    }

    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        // Varsayılan plan: hafta içi 09:00-17:00, hafta sonu kapalı.
        var model = new VeterinerFormViewModel
        {
            CalismaGunleri = Bicim.Hafta.Select(g => new CalismaGunu
            {
                Gun = g,
                Calisiyor = g is not (DayOfWeek.Saturday or DayOfWeek.Sunday)
            }).ToList()
        };
        await ListeleriDoldur(model);
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(VeterinerFormViewModel model)
    {
        model.Id = null;
        if (await userManager.FindByEmailAsync(model.Email) is not null)
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresiyle zaten bir hesap var.");
        if (!ModelState.IsValid)
        {
            await ListeleriDoldur(model);
            return View("Form", model);
        }

        // Hesap ve hekim kaydı birlikte oluşmalı: biri başarısız olursa diğeri de geri alınır (transaction).
        // UserManager da aynı DbContext'i kullandığı için ikisi aynı transaction içinde kalır.
        await using var islem = await db.Database.BeginTransactionAsync();

        var kullanici = new Kullanici
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true,
            Ad = model.Ad.Trim(),
            Soyad = model.Soyad.Trim()
        };
        var sonuc = await userManager.CreateAsync(kullanici, model.Sifre!);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            await ListeleriDoldur(model);
            return View("Form", model);
        }
        await userManager.AddToRoleAsync(kullanici, Roller.Veteriner);

        var veteriner = new Veteriner { KullaniciId = kullanici.Id };
        await FormdanKopyala(model, veteriner);
        db.Veterinerler.Add(veteriner);
        await db.SaveChangesAsync();

        await islem.CommitAsync();
        TempData["Bilgi"] = $"{veteriner.TamAd} eklendi. Giriş e-postası: {kullanici.Email}";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var veteriner = await HekimiGetir(id);
        if (veteriner is null)
            return NotFound();

        var model = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            Ad = veteriner.Ad,
            Soyad = veteriner.Soyad,
            Unvan = veteriner.Unvan,
            Email = veteriner.Kullanici?.Email ?? string.Empty,
            UzmanlikIdleri = veteriner.Uzmanliklar.Select(u => u.Id).ToList(),
            HizmetIdleri = veteriner.Hizmetler.Select(h => h.Id).ToList(),
            // Planda olmayan günler "çalışmıyor" olarak gelir.
            CalismaGunleri = Bicim.Hafta.Select(g =>
            {
                var kayit = veteriner.CalismaSaatleri.FirstOrDefault(c => c.Gun == g);
                return kayit is null
                    ? new CalismaGunu { Gun = g, Calisiyor = false }
                    : new CalismaGunu { Gun = g, Calisiyor = true, Baslangic = kayit.Baslangic, Bitis = kayit.Bitis };
            }).ToList()
        };
        await ListeleriDoldur(model);
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerFormViewModel model)
    {
        var veteriner = await HekimiGetir(id);
        if (veteriner is null)
            return NotFound();
        model.Id = id;

        // Hekimin hesabı yoksa (hesap silinmişse) yeni hesap için şifre gerekir.
        if (veteriner.Kullanici is null && string.IsNullOrWhiteSpace(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Bu hekimin hesabı yok; yeni hesap için şifre girin.");
        var baskaHesap = await userManager.FindByEmailAsync(model.Email);
        if (baskaHesap is not null && baskaHesap.Id != veteriner.KullaniciId)
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi başka bir hesapta kullanılıyor.");
        if (!ModelState.IsValid)
        {
            await ListeleriDoldur(model);
            return View("Form", model);
        }

        await using var islem = await db.Database.BeginTransactionAsync();

        var hesapHatalari = await HesabiGuncelle(veteriner, model);
        if (hesapHatalari.Count > 0)
        {
            foreach (var hata in hesapHatalari)
                ModelState.AddModelError(string.Empty, hata);
            await ListeleriDoldur(model);
            return View("Form", model);
        }

        await FormdanKopyala(model, veteriner);
        await db.SaveChangesAsync();
        await islem.CommitAsync();

        TempData["Bilgi"] = $"{veteriner.TamAd} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var veteriner = await db.Veterinerler.Include(v => v.Kullanici).FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner is null)
            return NotFound();

        if (await db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = $"{veteriner.TamAd} silinemez: bu hekime ait randevular var.";
            return RedirectToAction(nameof(Index));
        }

        // Hekimle birlikte giriş hesabı da silinir; yoksa artık hekim olmayan biri Veteriner rolüyle giriş yapabilirdi.
        await using var islem = await db.Database.BeginTransactionAsync();
        db.Veterinerler.Remove(veteriner);   // çalışma saatleri Cascade ile silinir
        await db.SaveChangesAsync();
        if (veteriner.Kullanici is not null)
            await userManager.DeleteAsync(veteriner.Kullanici);
        await islem.CommitAsync();

        TempData["Bilgi"] = $"{veteriner.TamAd} ve giriş hesabı silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---- Yardımcı metotlar ----

    private Task<Veteriner?> HekimiGetir(int id) =>
        db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.CalismaSaatleri)
            .FirstOrDefaultAsync(v => v.Id == id);

    // Form hatayla geri dönerken onay kutusu listeleri yeniden doldurulmalı (formdan gelmezler).
    private async Task ListeleriDoldur(VeterinerFormViewModel model)
    {
        model.TumUzmanliklar = await db.Uzmanliklar.OrderBy(u => u.Ad).ToListAsync();
        model.TumHizmetler = await db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
    }

    private async Task FormdanKopyala(VeterinerFormViewModel model, Veteriner veteriner)
    {
        veteriner.Ad = model.Ad.Trim();
        veteriner.Soyad = model.Soyad.Trim();
        veteriner.Unvan = string.IsNullOrWhiteSpace(model.Unvan) ? null : model.Unvan.Trim();

        // Çoktan çoğa: listeyi temizleyip seçilenleri ekliyoruz; EF Core ara tablodaki farkı kendisi hesaplar.
        veteriner.Uzmanliklar.Clear();
        foreach (var u in await db.Uzmanliklar.Where(u => model.UzmanlikIdleri.Contains(u.Id)).ToListAsync())
            veteriner.Uzmanliklar.Add(u);

        veteriner.Hizmetler.Clear();
        foreach (var h in await db.Hizmetler.Where(h => model.HizmetIdleri.Contains(h.Id)).ToListAsync())
            veteriner.Hizmetler.Add(h);

        // Haftalık plan: eskisini silip yalnızca çalışılan günleri yazıyoruz.
        db.CalismaSaatleri.RemoveRange(veteriner.CalismaSaatleri);
        veteriner.CalismaSaatleri = model.CalismaGunleri
            .Where(g => g.Calisiyor)
            .Select(g => new CalismaSaati { Gun = g.Gun, Baslangic = g.Baslangic, Bitis = g.Bitis })
            .ToList();
    }

    // E-posta, ad ve şifre değişikliklerini Identity hesabına yansıtır. Hata mesajlarını döner.
    private async Task<List<string>> HesabiGuncelle(Veteriner veteriner, VeterinerFormViewModel model)
    {
        IdentityResult sonuc;
        var kullanici = veteriner.Kullanici;

        if (kullanici is null)
        {
            kullanici = new Kullanici { UserName = model.Email, Email = model.Email, EmailConfirmed = true, Ad = model.Ad.Trim(), Soyad = model.Soyad.Trim() };
            sonuc = await userManager.CreateAsync(kullanici, model.Sifre!);
            if (!sonuc.Succeeded) return sonuc.Errors.Select(e => e.Description).ToList();
            await userManager.AddToRoleAsync(kullanici, Roller.Veteriner);
            veteriner.KullaniciId = kullanici.Id;
            return [];
        }

        kullanici.Ad = model.Ad.Trim();
        kullanici.Soyad = model.Soyad.Trim();
        kullanici.Email = model.Email;
        kullanici.UserName = model.Email;   // giriş e-postayla yapıldığı için kullanıcı adı da değişir
        sonuc = await userManager.UpdateAsync(kullanici);
        if (!sonuc.Succeeded) return sonuc.Errors.Select(e => e.Description).ToList();

        if (!string.IsNullOrWhiteSpace(model.Sifre))
        {
            // Admin eski şifreyi bilmez; sıfırlama token'ı ile yeni şifre atanır.
            var token = await userManager.GeneratePasswordResetTokenAsync(kullanici);
            sonuc = await userManager.ResetPasswordAsync(kullanici, token, model.Sifre);
            if (!sonuc.Succeeded) return sonuc.Errors.Select(e => e.Description).ToList();
        }
        return [];
    }
}
