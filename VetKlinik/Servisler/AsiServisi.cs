using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Yardimcilar;

namespace VetKlinik.Servisler;

// Aşı takviminin bir satırı: hangi hayvanın hangi aşısının sonraki dozu ne zaman.
public record AsiTakvimiSatiri(int HayvanId, string HayvanAdi, int AsiKaydiId, string AsiAdi, DateOnly SonrakiDozTarihi, int KalanGun, AsiDozDurumu Durum);

// Üyenin aşı karnesi ve yaklaşan dozları (salt okunur; aşıyı hekim girer).
public class AsiServisi(ApplicationDbContext db)
{
    // Hayvan bu üyenin değilse null (API 404 döner).
    public async Task<List<AsiKaydi>?> KarneAsync(string sahipId, int hayvanId)
    {
        if (!await db.EvcilHayvanlar.AnyAsync(e => e.Id == hayvanId && e.SahipId == sahipId))
            return null;
        return await db.AsiKayitlari
            .Where(a => a.EvcilHayvanId == hayvanId)
            .OrderByDescending(a => a.YapildigiTarih)
            .ToListAsync();
    }

    // Üyenin tüm hayvanları için önümüzdeki "gun" gün içindeki ve gecikmiş dozlar, tarihe göre sıralı.
    public async Task<List<AsiTakvimiSatiri>> TakvimAsync(string sahipId, int gun = 60)
    {
        var bugun = Bicim.Bugun;
        var sinir = bugun.AddDays(gun);

        var kayitlar = await db.AsiKayitlari
            .Where(a => a.EvcilHayvan!.SahipId == sahipId && a.SonrakiDozTarihi != null && a.SonrakiDozTarihi <= sinir)
            .Include(a => a.EvcilHayvan)
            .OrderBy(a => a.SonrakiDozTarihi)
            .ToListAsync();

        return kayitlar.Select(a => new AsiTakvimiSatiri(
            a.EvcilHayvanId, a.EvcilHayvan!.Ad, a.Id, a.AsiAdi, a.SonrakiDozTarihi!.Value,
            a.SonrakiDozTarihi.Value.DayNumber - bugun.DayNumber,
            a.DozDurumu(bugun))).ToList();
    }
}
