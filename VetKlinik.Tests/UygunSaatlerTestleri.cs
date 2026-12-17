using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Servisler;

namespace VetKlinik.Tests;

// RandevuServisi.UygunSaatlerAsync: hekimin boş randevu saatleri.
// Gerçek PostgreSQL yerine EF Core'un bellek içi (InMemory) veritabanı kullanılır; servis aynı kodla çalışır.
// Her test kendi veritabanını kurar (adı Guid olduğu için testler birbirini etkilemez).
public class UygunSaatlerTestleri
{
    private const int HekimId = 1, BaskaHekimId = 2;
    private const int MuayeneId = 1, CerrahiId = 2, VerilmeyenHizmetId = 3;   // 30 dk, 60 dk, hekimin vermediği hizmet

    // Bugünden sonraki ilk Pazartesi (1-7 gün sonra): hep gelecekte ve 30 gün sınırının içinde,
    // böylece "geçmiş saat" kuralı sonucu etkilemez.
    private static readonly DateOnly Pazartesi = SonrakiGun(DayOfWeek.Monday);

    private static DateOnly Bugun => DateOnly.FromDateTime(RandevuServisi.Simdi);

    private static DateOnly SonrakiGun(DayOfWeek istenen)
    {
        var gun = Bugun.AddDays(1);
        while (gun.DayOfWeek != istenen) gun = gun.AddDays(1);
        return gun;
    }

    private static TimeOnly S(string saat) => TimeOnly.Parse(saat);

    // Klinik ve iki hekim. Hekim 1 Muayene ve Cerrahi verir, yalnızca Pazartesi çalışır.
    private static ApplicationDbContext VeritabaniKur(string klinikAcilis = "09:00", string klinikKapanis = "19:00",
                                                     string hekimBaslangic = "09:00", string hekimBitis = "17:00")
    {
        var secenekler = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new ApplicationDbContext(secenekler);

        var muayene = new Hizmet { Id = MuayeneId, Ad = "Muayene", SureDakika = 30, Ucret = 500 };
        var cerrahi = new Hizmet { Id = CerrahiId, Ad = "Cerrahi", SureDakika = 60, Ucret = 3000 };
        db.Hizmetler.Add(new Hizmet { Id = VerilmeyenHizmetId, Ad = "Tırnak kesimi", SureDakika = 15, Ucret = 200 });

        db.Klinikler.Add(new Klinik { Id = 1, Ad = "Test Kliniği", AcilisSaati = S(klinikAcilis), KapanisSaati = S(klinikKapanis) });
        db.Veterinerler.Add(new Veteriner
        {
            Id = HekimId, Ad = "Ayşe", Soyad = "Yılmaz",
            Hizmetler = { muayene, cerrahi },
            CalismaSaatleri = { new CalismaSaati { Gun = DayOfWeek.Monday, Baslangic = S(hekimBaslangic), Bitis = S(hekimBitis) } }
        });
        db.Veterinerler.Add(new Veteriner
        {
            Id = BaskaHekimId, Ad = "Mehmet", Soyad = "Demir",
            Hizmetler = { muayene },
            CalismaSaatleri = { new CalismaSaati { Gun = DayOfWeek.Monday, Baslangic = S("09:00"), Bitis = S("17:00") } }
        });
        db.SaveChanges();
        return db;
    }

    private static Randevu RandevuEkle(ApplicationDbContext db, DateOnly gun, string saat, RandevuDurumu durum,
                                       int hekimId = HekimId, int sureDakika = 30)
    {
        var baslangic = gun.ToDateTime(S(saat));
        var randevu = new Randevu
        {
            VeterinerId = hekimId, HizmetId = MuayeneId, EvcilHayvanId = 1,
            BaslangicZamani = baslangic, BitisZamani = baslangic.AddMinutes(sureDakika),
            SureDakika = sureDakika, Durum = durum
        };
        db.Randevular.Add(randevu);
        db.SaveChanges();
        return randevu;
    }

    // Hekim 1'e Pazartesi dışında bir gün için de çalışma saati ekler (tarih sınırı testleri için).
    private static void CalismaGunuEkle(ApplicationDbContext db, DateOnly gun)
    {
        if (gun.DayOfWeek == DayOfWeek.Monday) return;
        db.Add(new CalismaSaati { VeterinerId = HekimId, Gun = gun.DayOfWeek, Baslangic = S("09:00"), Bitis = S("17:00") });
        db.SaveChanges();
    }

    // ---- Çalışma saati, klinik saati ve hizmet süresi ----

    [Fact]
    public async Task HekimSaatiIleKlinikSaatininKesisiminiVerir()
    {
        // Hekim 08:00-20:00 çalışıyor ama klinik 09:00-18:00 açık: randevu yalnızca 09:00-18:00 arasında.
        using var db = VeritabaniKur(klinikAcilis: "09:00", klinikKapanis: "18:00", hekimBaslangic: "08:00", hekimBitis: "20:00");

        var saatler = await new RandevuServisi(db).UygunSaatlerAsync(HekimId, MuayeneId, Pazartesi);

        Assert.Equal(S("09:00"), saatler.First());
        Assert.Equal(S("17:30"), saatler.Last());   // 30 dk'lık muayene 18:00'de biter
        Assert.Equal(35, saatler.Count);              // 09:00-17:30 arası, 15 dakikada bir
    }

    [Fact]
    public async Task SaatlerOnBesDakikaArayla()
    {
        using var db = VeritabaniKur();

        var saatler = await new RandevuServisi(db).UygunSaatlerAsync(HekimId, MuayeneId, Pazartesi);

        for (var i = 1; i < saatler.Count; i++)
            Assert.Equal(TimeSpan.FromMinutes(RandevuServisi.AdimDakika), saatler[i] - saatler[i - 1]);
    }

    [Fact]
    public async Task HizmetSuresiMesaiBitiminiAsmaz()
    {
        // Hekim 09:00-12:00; 60 dk'lık cerrahi en geç 11:00'de başlar.
        using var db = VeritabaniKur(hekimBaslangic: "09:00", hekimBitis: "12:00");

        var saatler = await new RandevuServisi(db).UygunSaatlerAsync(HekimId, CerrahiId, Pazartesi);

        Assert.Equal(S("11:00"), saatler.Last());
        Assert.DoesNotContain(S("11:15"), saatler);
        Assert.Equal(9, saatler.Count);   // 09:00, 09:15, ..., 11:00
    }

    [Fact]
    public async Task HekimCalismadigiGun_BosListe()
    {
        using var db = VeritabaniKur();

        var sali = Pazartesi.AddDays(1);
        var saatler = await new RandevuServisi(db).UygunSaatlerAsync(HekimId, MuayeneId, sali);

        Assert.Empty(saatler);
    }

    [Fact]
    public async Task HekimHizmetiVermiyorsa_BosListe()
    {
        using var db = VeritabaniKur();

        var saatler = await new RandevuServisi(db).UygunSaatlerAsync(HekimId, VerilmeyenHizmetId, Pazartesi);

        Assert.Empty(saatler);
    }

    // ---- Dolu saatler ----

    [Fact]
    public async Task DoluSaatVeOnunlaCakisanSaatlerListedeYok()
    {
        using var db = VeritabaniKur();
        RandevuEkle(db, Pazartesi, "10:00", RandevuDurumu.Onaylandi);   // 10:00-10:30 dolu

        var saatler = await new RandevuServisi(db).UygunSaatlerAsync(HekimId, MuayeneId, Pazartesi);

        Assert.Contains(S("09:30"), saatler);         // 09:30-10:00: uç uca, çakışmaz
        Assert.DoesNotContain(S("09:45"), saatler);   // 09:45-10:15 çakışır
        Assert.DoesNotContain(S("10:00"), saatler);
        Assert.DoesNotContain(S("10:15"), saatler);
        Assert.Contains(S("10:30"), saatler);         // dolu randevu bitince boş
    }

    // Bekleyen ve onaylı randevu saati tutar; reddedilen ve iptal edilen saati boşaltır.
    [Theory]
    [InlineData(RandevuDurumu.Bekliyor, true)]
    [InlineData(RandevuDurumu.Onaylandi, true)]
    [InlineData(RandevuDurumu.Reddedildi, false)]
    [InlineData(RandevuDurumu.IptalEdildi, false)]
    public async Task RandevuDurumunaGoreSaatDoluVeyaBos(RandevuDurumu durum, bool saatDolu)
    {
        using var db = VeritabaniKur();
        RandevuEkle(db, Pazartesi, "10:00", durum);

        var saatler = await new RandevuServisi(db).UygunSaatlerAsync(HekimId, MuayeneId, Pazartesi);

        Assert.Equal(!saatDolu, saatler.Contains(S("10:00")));
    }

    [Fact]
    public async Task BaskaHekiminRandevusuBuHekimiEtkilemez()
    {
        using var db = VeritabaniKur();
        RandevuEkle(db, Pazartesi, "10:00", RandevuDurumu.Onaylandi, hekimId: BaskaHekimId);

        var saatler = await new RandevuServisi(db).UygunSaatlerAsync(HekimId, MuayeneId, Pazartesi);

        Assert.Contains(S("10:00"), saatler);
    }

    [Fact]
    public async Task DegistirilenRandevuKendiSaatiniBosaltir()
    {
        // Randevu değiştirilirken randevunun kendisi sayılmaz; yoksa kendi eski saatiyle çakışırdı.
        using var db = VeritabaniKur();
        var randevu = RandevuEkle(db, Pazartesi, "10:00", RandevuDurumu.Onaylandi);
        var servis = new RandevuServisi(db);

        Assert.DoesNotContain(S("10:00"), await servis.UygunSaatlerAsync(HekimId, MuayeneId, Pazartesi));
        Assert.Contains(S("10:00"), await servis.UygunSaatlerAsync(HekimId, MuayeneId, Pazartesi, haricRandevuId: randevu.Id));
    }

    // ---- Tarih sınırları ----

    [Theory]
    [InlineData(30, true)]    // en fazla 30 gün sonrası
    [InlineData(31, false)]
    [InlineData(-1, false)]   // geçmiş gün
    public async Task YalnizcaBugunIle30GunSonrasiArasi(int gunSonra, bool saatVar)
    {
        using var db = VeritabaniKur();
        var gun = Bugun.AddDays(gunSonra);
        CalismaGunuEkle(db, gun);   // hekim o gün çalışıyor; sonuç yalnızca tarih kuralına bağlı kalsın

        var saatler = await new RandevuServisi(db).UygunSaatlerAsync(HekimId, MuayeneId, gun);

        Assert.Equal(saatVar, saatler.Count > 0);
    }

    [Fact]
    public async Task BugununGecmisSaatleriVerilmez()
    {
        // Klinik ve hekim bütün gün açık; şu andan önceki saatler listede olmamalı.
        using var db = VeritabaniKur(klinikAcilis: "00:00", klinikKapanis: "23:59");
        db.Add(new CalismaSaati { VeterinerId = HekimId, Gun = Bugun.DayOfWeek, Baslangic = S("00:00"), Bitis = S("23:59") });
        db.SaveChanges();

        var saatler = await new RandevuServisi(db).UygunSaatlerAsync(HekimId, MuayeneId, Bugun);

        Assert.DoesNotContain(S("00:00"), saatler);
        Assert.All(saatler, s => Assert.True(Bugun.ToDateTime(s) > RandevuServisi.Simdi));
    }

    // ---- API ve MCP'nin kullandığı UygunSaatleriSorgulaAsync: hata türleri ----

    [Fact]
    public async Task Sorgula_OlmayanHekim_Bulunamadi()
    {
        using var db = VeritabaniKur();

        var sonuc = await new RandevuServisi(db).UygunSaatleriSorgulaAsync(99, MuayeneId, Pazartesi);

        Assert.Equal(SonucTuru.Bulunamadi, sonuc.Tur);   // API: 404
    }

    [Fact]
    public async Task Sorgula_AralikDisiGun_Gecersiz()
    {
        using var db = VeritabaniKur();

        var sonuc = await new RandevuServisi(db).UygunSaatleriSorgulaAsync(HekimId, MuayeneId, Bugun.AddDays(31));

        Assert.Equal(SonucTuru.Gecersiz, sonuc.Tur);     // API: 400
    }

    [Fact]
    public async Task Sorgula_GecerliIstek_SureVeSaatlerleDoner()
    {
        using var db = VeritabaniKur();

        var sonuc = await new RandevuServisi(db).UygunSaatleriSorgulaAsync(HekimId, MuayeneId, Pazartesi);

        Assert.True(sonuc.Basarili);                     // API: 200
        Assert.Equal(30, sonuc.Deger!.SureDakika);
        Assert.NotEmpty(sonuc.Deger.Saatler);
    }
}
