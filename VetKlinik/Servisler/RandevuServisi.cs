using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Data;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Servisler;

// Randevu iş kuralları tek yerde: MVC sayfaları, REST API ve MCP sunucusu aynı kuralları buradan kullanır.
public class RandevuServisi(ApplicationDbContext db)
{
    public const int AdimDakika = 15;         // uygun saatler 15 dakikada bir önerilir
    public const int EnFazlaGunSonra = 30;    // en fazla 30 gün sonrasına randevu alınır
    public const int IptalSinirSaat = 24;     // üye en geç 24 saat önce iptal edebilir

    // Randevu saatleri kliniğin yerel saatidir.
    public static DateTime Simdi => DateTime.Now;

    // Saati dolu sayılan randevular: bekleyen ve onaylanan. Reddedilen ve iptal edilen saati boşaltır.
    private IQueryable<Randevu> SaatiDoluRandevular() =>
        db.Randevular.Where(r => r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi);

    // İki aralık [a1, a2) ve [b1, b2) çakışır mı? Biri diğeri bitmeden başlıyorsa çakışır.
    // Örnek: 10:00-10:30 ile 10:15-11:15 çakışır; 10:00-10:30 ile 10:30-11:00 çakışmaz (uç uca).
    public static bool Cakisir(DateTime a1, DateTime a2, DateTime b1, DateTime b2) => a1 < b2 && b1 < a2;

    // Seçilen hekimin, seçilen hizmet için o gündeki boş başlangıç saatleri.
    // API ve MCP için: girdiyi kontrol edip hata türüyle döner (hekim/hizmet yok -> Bulunamadi, gün aralık dışı -> Gecersiz).
    public async Task<IslemSonucu<UygunSaatler>> UygunSaatleriSorgulaAsync(int veterinerId, int hizmetId, DateOnly gun)
    {
        var hizmet = await db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null || !await db.Veterinerler.AnyAsync(v => v.Id == veterinerId))
            return IslemSonucu<UygunSaatler>.Hatali(IslemSonucu.Bulunamadi("Hekim veya hizmet bulunamadı."));

        var bugun = DateOnly.FromDateTime(Simdi);
        if (gun < bugun || gun > bugun.AddDays(EnFazlaGunSonra))
            return IslemSonucu<UygunSaatler>.Hatali(IslemSonucu.Gecersiz($"Gün, bugün ile {EnFazlaGunSonra} gün sonrası arasında olmalıdır."));

        var saatler = await UygunSaatlerAsync(veterinerId, hizmetId, gun);
        return IslemSonucu<UygunSaatler>.Tamamlandi(new UygunSaatler(hizmet.SureDakika, saatler));
    }

    public async Task<List<TimeOnly>> UygunSaatlerAsync(int veterinerId, int hizmetId, DateOnly gun)
    {
        var bugun = DateOnly.FromDateTime(Simdi);
        if (gun < bugun || gun > bugun.AddDays(EnFazlaGunSonra))
            return [];

        var hizmet = await db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null)
            return [];

        // Hekim bu hizmeti veriyor mu ve o gün çalışıyor mu?
        var veteriner = await db.Veterinerler
            .Include(v => v.CalismaSaatleri)
            .FirstOrDefaultAsync(v => v.Id == veterinerId && v.Hizmetler.Any(h => h.Id == hizmetId));
        var calisma = veteriner?.CalismaSaatleri.FirstOrDefault(c => c.Gun == gun.DayOfWeek);
        if (calisma is null)
            return [];

        // Hekimin çalışma saati ile kliniğin açık olduğu saatlerin kesişimi.
        var klinik = await db.Klinikler.FirstAsync();
        var acilis = calisma.Baslangic > klinik.AcilisSaati ? calisma.Baslangic : klinik.AcilisSaati;
        var kapanis = calisma.Bitis < klinik.KapanisSaati ? calisma.Bitis : klinik.KapanisSaati;

        // O gün hekimin dolu aralıkları (tek sorguyla, sonra bellekte karşılaştırılır).
        var gunBasi = gun.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);
        var dolu = await SaatiDoluRandevular()
            .Where(r => r.VeterinerId == veterinerId && r.BaslangicZamani < gunSonu && r.BitisZamani > gunBasi)
            .Select(r => new { r.BaslangicZamani, r.BitisZamani })
            .ToListAsync();

        var saatler = new List<TimeOnly>();
        var sure = TimeSpan.FromMinutes(hizmet.SureDakika);
        // Hizmetin süresi kapanıştan önce bitecek şekilde 15 dakikada bir aday saat dene.
        for (var t = gun.ToDateTime(acilis); t + sure <= gun.ToDateTime(kapanis); t = t.AddMinutes(AdimDakika))
        {
            if (t <= Simdi)
                continue;   // geçmiş saat
            if (dolu.Any(d => Cakisir(t, t + sure, d.BaslangicZamani, d.BitisZamani)))
                continue;   // hekimin başka randevusuyla çakışıyor
            saatler.Add(TimeOnly.FromDateTime(t));
        }
        return saatler;
    }

    // Üyenin hayvanı için "Bekliyor" durumunda randevu oluşturur.
    public async Task<IslemSonucu<Randevu>> OlusturAsync(string sahipId, int evcilHayvanId, int veterinerId, int hizmetId, DateTime baslangic)
    {
        // Serializable: iki kişi aynı anda aynı saate istek gönderirse PostgreSQL birini geri çevirir.
        // Böylece "kontrol ettim, boştu" ile "kaydettim" arasında başkasının araya girmesi engellenir.
        await using var islem = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            // Hayvan bu üyenin mi? (başkasının hayvanına randevu alınamaz)
            var hayvan = await db.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == sahipId);
            if (hayvan is null)
                return IslemSonucu<Randevu>.Hatali(IslemSonucu.Bulunamadi("Evcil hayvan bulunamadı."));

            var hizmet = await db.Hizmetler.FindAsync(hizmetId);
            if (hizmet is null)
                return IslemSonucu<Randevu>.Hatali(IslemSonucu.Bulunamadi("Hizmet bulunamadı."));

            // Uygun saatler listesinde olmayan bir saat kabul edilmez. Bu tek kontrol şunları kapsar:
            // hekim hizmeti veriyor mu, o gün çalışıyor mu, saat 15 dakikalık düzende mi, geçmiş/30 günden sonra mı, çakışma var mı.
            var uygun = await UygunSaatlerAsync(veterinerId, hizmetId, DateOnly.FromDateTime(baslangic));
            if (!uygun.Contains(TimeOnly.FromDateTime(baslangic)))
                return IslemSonucu<Randevu>.Hatali(IslemSonucu.Cakisma("Seçilen saat uygun değil. Lütfen listeden boş bir saat seçin."));

            // Aynı hayvanın aynı saatlerde başka bir hekimde randevusu olmasın.
            var bitis = baslangic.AddMinutes(hizmet.SureDakika);
            if (await SaatiDoluRandevular().AnyAsync(r => r.EvcilHayvanId == evcilHayvanId && r.BaslangicZamani < bitis && baslangic < r.BitisZamani))
                return IslemSonucu<Randevu>.Hatali(IslemSonucu.Cakisma($"{hayvan.Ad} için bu saatlerde başka bir randevu var."));

            var randevu = new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                BaslangicZamani = baslangic,
                BitisZamani = bitis,
                SureDakika = hizmet.SureDakika,   // o anki süre ve ücret randevuya kopyalanır
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor
            };
            db.Randevular.Add(randevu);
            await db.SaveChangesAsync();
            await islem.CommitAsync();
            return IslemSonucu<Randevu>.Tamamlandi(randevu);
        }
        catch (Exception ex) when (SerilestirmeHatasi(ex))
        {
            db.ChangeTracker.Clear();
            return IslemSonucu<Randevu>.Hatali(IslemSonucu.Cakisma("Bu saat az önce başka bir randevuyla doldu. Lütfen başka bir saat seçin."));
        }
    }

    // Üyenin tüm randevuları (hayvan, hekim ve hizmet bilgisiyle). MVC sayfası, API ve MCP bu sorgudan başlar.
    public IQueryable<Randevu> UyeninRandevulari(string sahipId) =>
        db.Randevular
            .Where(r => r.EvcilHayvan!.SahipId == sahipId)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet);

    public static bool IptalEdilebilir(Randevu r) =>
        r.Durum is RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi
        && r.BaslangicZamani - Simdi >= TimeSpan.FromHours(IptalSinirSaat);

    public async Task<IslemSonucu> IptalEtAsync(string sahipId, int randevuId)
    {
        var randevu = await db.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == sahipId);
        if (randevu is null)
            return IslemSonucu.Bulunamadi("Randevu bulunamadı.");
        if (!IptalEdilebilir(randevu))
            return IslemSonucu.Cakisma($"Bu randevu iptal edilemez: yalnızca bekleyen veya onaylanmış randevular, en geç {IptalSinirSaat} saat önce iptal edilebilir.");

        randevu.Durum = RandevuDurumu.IptalEdildi;
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam;
    }

    // ---- Hekim ve admin işlemleri ----
    // veterinerId: işlemi yapan hekim. Admin için null verilir: admin her hekimin randevusunu yönetebilir.
    // Hekim yalnızca kendi randevularını bulabilir; başkasınınki "bulunamadı" döner.
    private Task<Randevu?> YetkiliRandevuAsync(int randevuId, int? veterinerId) =>
        db.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId && (veterinerId == null || r.VeterinerId == veterinerId));

    // Giriş yapan kullanıcının hekim kaydı (yoksa null).
    public async Task<int?> HekimIdAsync(string kullaniciId) =>
        await db.Veterinerler.Where(v => v.KullaniciId == kullaniciId).Select(v => (int?)v.Id).FirstOrDefaultAsync();

    // Bekleyen randevuyu onaylar.
    public async Task<IslemSonucu> OnaylaAsync(int randevuId, int? veterinerId)
    {
        var r = await YetkiliRandevuAsync(randevuId, veterinerId);
        if (r is null) return IslemSonucu.Bulunamadi("Randevu bulunamadı.");
        if (r.Durum != RandevuDurumu.Bekliyor) return IslemSonucu.Cakisma("Yalnızca bekleyen randevular onaylanabilir.");
        if (r.BaslangicZamani <= Simdi) return IslemSonucu.Cakisma("Saati geçmiş bir randevu onaylanamaz.");

        // Bekleyen randevu saati zaten tutuyordu; onaylarken yeniden çakışma kontrolüne gerek yok.
        r.Durum = RandevuDurumu.Onaylandi;
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam;
    }

    // Bekleyen ya da onaylanmış (henüz gelmemiş) randevuyu reddeder; saat boşalır.
    public async Task<IslemSonucu> ReddetAsync(int randevuId, int? veterinerId, string? neden)
    {
        var r = await YetkiliRandevuAsync(randevuId, veterinerId);
        if (r is null) return IslemSonucu.Bulunamadi("Randevu bulunamadı.");
        if (r.Durum is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi)) return IslemSonucu.Cakisma("Bu randevu reddedilemez.");
        if (r.BaslangicZamani <= Simdi) return IslemSonucu.Cakisma("Saati geçmiş bir randevu reddedilemez.");

        neden = string.IsNullOrWhiteSpace(neden) ? null : neden.Trim();
        if (neden?.Length > 300) return IslemSonucu.Gecersiz("Ret nedeni en fazla 300 karakter olabilir.");

        r.Durum = RandevuDurumu.Reddedildi;
        r.RetNedeni = neden;
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam;
    }

    // Saati gelmiş onaylı randevuyu muayene notuyla tamamlar. Yalnızca randevunun hekimi yapabilir.
    public static bool Tamamlanabilir(Randevu r) => r.Durum == RandevuDurumu.Onaylandi && r.BaslangicZamani <= Simdi;

    public async Task<IslemSonucu> TamamlaAsync(int randevuId, int veterinerId, string muayeneNotu)
    {
        var r = await YetkiliRandevuAsync(randevuId, veterinerId);
        if (r is null) return IslemSonucu.Bulunamadi("Randevu bulunamadı.");
        if (!Tamamlanabilir(r)) return IslemSonucu.Cakisma("Yalnızca saati gelmiş onaylı randevular tamamlanabilir.");

        r.MuayeneNotu = muayeneNotu.Trim();
        r.Durum = RandevuDurumu.Tamamlandi;
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam;
    }

    // PostgreSQL "serialization failure" (40001): eşzamanlı işlem çakıştı.
    // EF Core bu hatayı birkaç katman sarar (InvalidOperationException > DbUpdateException > PostgresException),
    // bu yüzden iç içe tüm hatalara bakıyoruz.
    private static bool SerilestirmeHatasi(Exception ex)
    {
        for (Exception? e = ex; e is not null; e = e.InnerException)
            if (e is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure })
                return true;
        return false;
    }
}

public record UygunSaatler(int SureDakika, List<TimeOnly> Saatler);
