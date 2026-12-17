using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Admin.Controllers;

// Kayıtlı üyelerin salt okunur listesi. Üye hesapları kayıt sayfasından açılır; admin burada yalnızca görür ve arar.
// Yetki AdminController'dan gelir: Admin rolü olmayan bu sayfayı açamaz.
public class UyeController(ApplicationDbContext db) : AdminController
{
    // Arama metni adres çubuğunda durur: /Admin/Uye?ara=yilmaz
    public async Task<IActionResult> Index(string? ara)
    {
        // Yalnızca Üye rolündeki hesaplar; admin ve hekim hesapları listelenmez.
        var uyeRolId = await db.Roles.Where(r => r.Name == Roller.Uye).Select(r => r.Id).FirstOrDefaultAsync();
        var uyeler = db.Users.Where(k => db.UserRoles.Any(ur => ur.UserId == k.Id && ur.RoleId == uyeRolId));
        var toplam = await uyeler.CountAsync();

        // Arama: ad-soyad veya e-postada geçen metin, büyük/küçük harf fark etmeden (PostgreSQL ILIKE).
        ara = string.IsNullOrWhiteSpace(ara) ? null : ara.Trim();
        if (ara is not null)
        {
            var desen = $"%{ara}%";
            uyeler = uyeler.Where(k => EF.Functions.ILike(k.Ad + " " + k.Soyad, desen) || EF.Functions.ILike(k.Email!, desen));
        }

        // Hayvan ve randevu sayıları alt sorgu olarak aynı SQL'de hesaplanır; her üye için ayrı sorgu atılmaz.
        var satirlar = await uyeler
            .OrderBy(k => k.Ad).ThenBy(k => k.Soyad)
            .Select(k => new UyeSatiri(k.Ad, k.Soyad, k.Email, k.PhoneNumber,
                db.EvcilHayvanlar.Count(e => e.SahipId == k.Id),
                db.Randevular.Count(r => r.EvcilHayvan!.SahipId == k.Id)))
            .ToListAsync();

        return View(new UyeListesiViewModel { Ara = ara, Uyeler = satirlar, ToplamUye = toplam });
    }
}
