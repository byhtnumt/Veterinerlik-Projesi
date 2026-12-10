using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Yardimcilar;

namespace VetKlinik.Servisler;

// Formdan ya da API'den gelen hayvan bilgisi (fotoğraf hariç).
public record EvcilHayvanBilgisi(string Ad, HayvanTuru Tur, string? Irk, DateOnly DogumTarihi, decimal Kilo);

// Üyenin evcil hayvanları. Her metot sahipId alır ve yalnızca o kişinin hayvanlarında çalışır:
// başkasının hayvanı "bulunamadı" olarak döner. MVC, REST API ve MCP bu servisi kullanır.
public class EvcilHayvanServisi(ApplicationDbContext db, FotografServisi fotograflar)
{
    public IQueryable<EvcilHayvan> SahibininHayvanlari(string sahipId) =>
        db.EvcilHayvanlar.Where(e => e.SahipId == sahipId);

    public Task<EvcilHayvan?> BulAsync(string sahipId, int id) =>
        SahibininHayvanlari(sahipId)
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.Id == id);

    // Form ve API için ortak iş kuralı; hata yoksa null.
    public static string? DogumTarihiHatasi(DateOnly? dogum)
    {
        if (dogum > Bicim.Bugun) return "Doğum tarihi bugünden sonra olamaz.";
        if (dogum < new DateOnly(1980, 1, 1)) return "Doğum tarihini kontrol edin.";
        return null;
    }

    public async Task<EvcilHayvan> EkleAsync(string sahipId, EvcilHayvanBilgisi bilgi, string? fotografYolu = null)
    {
        var hayvan = new EvcilHayvan { SahipId = sahipId, FotografYolu = fotografYolu };
        Uygula(hayvan, bilgi);
        db.EvcilHayvanlar.Add(hayvan);
        await db.SaveChangesAsync();
        return hayvan;
    }

    // hayvan BulAsync ile alınmış (yani sahibi doğrulanmış) kayıt olmalı.
    public async Task GuncelleAsync(EvcilHayvan hayvan, EvcilHayvanBilgisi bilgi)
    {
        Uygula(hayvan, bilgi);
        await db.SaveChangesAsync();
    }

    // Tıbbi geçmiş korunur: aşı kaydı veya randevusu olan hayvan silinemez (409).
    public async Task<IslemSonucu> SilAsync(string sahipId, int id)
    {
        var hayvan = await SahibininHayvanlari(sahipId).FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan is null)
            return IslemSonucu.Bulunamadi("Evcil hayvan bulunamadı.");

        var gecmisVar = await db.AsiKayitlari.AnyAsync(a => a.EvcilHayvanId == id)
                     || await db.Randevular.AnyAsync(r => r.EvcilHayvanId == id);
        if (gecmisVar)
            return IslemSonucu.Cakisma($"{hayvan.Ad} silinemez: aşı kaydı veya randevu geçmişi var.");

        db.EvcilHayvanlar.Remove(hayvan);
        await db.SaveChangesAsync();
        fotograflar.Sil(hayvan.FotografYolu);
        return IslemSonucu.Tamam;
    }

    private static void Uygula(EvcilHayvan hayvan, EvcilHayvanBilgisi bilgi)
    {
        hayvan.Ad = bilgi.Ad.Trim();
        hayvan.Tur = bilgi.Tur;
        hayvan.Irk = string.IsNullOrWhiteSpace(bilgi.Irk) ? null : bilgi.Irk.Trim();
        hayvan.DogumTarihi = bilgi.DogumTarihi;
        hayvan.Kilo = bilgi.Kilo;
    }
}
