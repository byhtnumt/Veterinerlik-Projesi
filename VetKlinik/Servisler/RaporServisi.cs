using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Servisler;

// Hizmet türüne göre randevu sayısı ve ciro raporunun bir satırı.
public record HizmetRaporSatiri(
    int HizmetId, string HizmetAdi,
    int ToplamRandevu, int Tamamlanan, int BekleyenVeOnayli, int IptalVeRet,
    decimal Ciro);

// Yönetici raporları. Hesaplama burada; REST API yalnızca sonucu DTO'ya çevirir.
public class RaporServisi(ApplicationDbContext db)
{
    // Tarih aralığı verilmezse tüm randevular sayılır. Aralık en fazla bir yıl olabilir.
    public async Task<IslemSonucu<List<HizmetRaporSatiri>>> HizmetRaporuAsync(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic is not null && bitis is not null)
        {
            if (baslangic > bitis)
                return IslemSonucu<List<HizmetRaporSatiri>>.Hatali(IslemSonucu.Gecersiz("Başlangıç tarihi bitiş tarihinden sonra olamaz."));
            if (bitis.Value.DayNumber - baslangic.Value.DayNumber > 366)
                return IslemSonucu<List<HizmetRaporSatiri>>.Hatali(IslemSonucu.Gecersiz("Tarih aralığı en fazla bir yıl olabilir."));
        }

        // 1) LINQ: tarih filtresi yalnızca verildiyse sorguya eklenir.
        IQueryable<Randevu> randevular = db.Randevular;
        if (baslangic is not null)
            randevular = randevular.Where(r => r.BaslangicZamani >= baslangic.Value.ToDateTime(TimeOnly.MinValue));
        if (bitis is not null)
            randevular = randevular.Where(r => r.BaslangicZamani < bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));

        // 2) LINQ GroupBy: hizmete göre gruplanır; sayım ve toplam veritabanında (SQL GROUP BY) yapılır.
        //    Ciro yalnızca tamamlanan randevulardan hesaplanır, çünkü ücret hizmet verilince kesinleşir.
        //    Ücret randevu anında kaydedildiği için hizmetin fiyatı sonradan değişse de eski ciro bozulmaz.
        var gruplar = await randevular
            .GroupBy(r => r.HizmetId)
            .Select(g => new
            {
                HizmetId = g.Key,
                Toplam = g.Count(),
                Tamamlanan = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                BekleyenVeOnayli = g.Count(r => r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi),
                IptalVeRet = g.Count(r => r.Durum == RandevuDurumu.IptalEdildi || r.Durum == RandevuDurumu.Reddedildi),
                Ciro = g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret)
            })
            .ToDictionaryAsync(x => x.HizmetId);

        // 3) Hiç randevusu olmayan hizmetler de raporda 0 ile görünsün diye tüm hizmetlerle birleştirilir.
        var hizmetler = await db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        var satirlar = hizmetler
            .Select(h => gruplar.TryGetValue(h.Id, out var g)
                ? new HizmetRaporSatiri(h.Id, h.Ad, g.Toplam, g.Tamamlanan, g.BekleyenVeOnayli, g.IptalVeRet, g.Ciro)
                : new HizmetRaporSatiri(h.Id, h.Ad, 0, 0, 0, 0, 0m))
            .OrderByDescending(s => s.Ciro)
            .ThenByDescending(s => s.ToplamRandevu)
            .ToList();

        return IslemSonucu<List<HizmetRaporSatiri>>.Tamamlandi(satirlar);
    }
}
