using VetKlinik.Models;
using VetKlinik.Servisler;

namespace VetKlinik.Tests;

// RandevuServisi'ndeki statik kurallar: veritabanı gerekmez, yalnızca Randevu nesnesine ve saate bakarlar.
// Kurallar şimdiki saate (RandevuServisi.Simdi) göre çalıştığı için randevular "şimdiden X sonra" diye kurulur.
// Tam 24 saat sınırı yerine 23 sa 59 dk / 24 sa 1 dk kullanılır: test çalışırken geçen birkaç milisaniye sonucu değiştirmesin.
public class RandevuKurallariTestleri
{
    private static readonly TimeSpan SinirAlti = TimeSpan.FromHours(24) - TimeSpan.FromMinutes(1);
    private static readonly TimeSpan SinirUstu = TimeSpan.FromHours(24) + TimeSpan.FromMinutes(1);

    private static Randevu RandevuKur(RandevuDurumu durum, TimeSpan simdidenSonra, string? muayeneNotu = null)
    {
        var baslangic = RandevuServisi.Simdi + simdidenSonra;
        return new Randevu
        {
            Durum = durum,
            BaslangicZamani = baslangic,
            BitisZamani = baslangic.AddMinutes(30),
            SureDakika = 30,
            MuayeneNotu = muayeneNotu
        };
    }

    // ---- Cakisir: [a1, a2) ve [b1, b2) aralıkları ----

    [Theory]
    [InlineData("10:00", "10:30", "10:15", "11:15", true)]    // kısmen üst üste
    [InlineData("10:00", "12:00", "10:30", "11:00", true)]    // biri diğerinin içinde
    [InlineData("10:00", "10:30", "10:00", "10:30", true)]    // aynı aralık
    [InlineData("10:00", "10:30", "10:30", "11:00", false)]   // uç uca: biri bitince öteki başlıyor
    [InlineData("10:30", "11:00", "10:00", "10:30", false)]   // uç uca, ters sıra
    [InlineData("10:00", "10:30", "11:00", "11:30", false)]   // arada boşluk var
    public void Cakisir_AraliklariDogruKarsilastirir(string a1, string a2, string b1, string b2, bool beklenen)
    {
        var gun = new DateOnly(2026, 12, 21);
        DateTime Saat(string s) => gun.ToDateTime(TimeOnly.Parse(s));

        Assert.Equal(beklenen, RandevuServisi.Cakisir(Saat(a1), Saat(a2), Saat(b1), Saat(b2)));
    }

    // ---- IptalEdilebilir / UyeDegistirebilir: bekleyen veya onaylı, en geç 24 saat önce ----

    [Theory]
    [InlineData(RandevuDurumu.Bekliyor)]
    [InlineData(RandevuDurumu.Onaylandi)]
    public void IptalEdilebilir_24SaattenFazlaVarsa_Evet(RandevuDurumu durum)
    {
        Assert.True(RandevuServisi.IptalEdilebilir(RandevuKur(durum, SinirUstu)));
    }

    [Fact]
    public void IptalEdilebilir_24SaattenAzKaldiysa_Hayir()
    {
        Assert.False(RandevuServisi.IptalEdilebilir(RandevuKur(RandevuDurumu.Onaylandi, SinirAlti)));
    }

    [Theory]
    [InlineData(RandevuDurumu.Reddedildi)]
    [InlineData(RandevuDurumu.Tamamlandi)]
    [InlineData(RandevuDurumu.IptalEdildi)]
    public void IptalEdilebilir_KapanmisRandevu_Hayir(RandevuDurumu durum)
    {
        Assert.False(RandevuServisi.IptalEdilebilir(RandevuKur(durum, TimeSpan.FromDays(3))));
    }

    [Fact]
    public void UyeDegistirebilir_IptalIleAyniSiniriKullanir()
    {
        Assert.True(RandevuServisi.UyeDegistirebilir(RandevuKur(RandevuDurumu.Onaylandi, SinirUstu)));
        Assert.False(RandevuServisi.UyeDegistirebilir(RandevuKur(RandevuDurumu.Onaylandi, SinirAlti)));
    }

    // ---- AdminDegistirebilir: 24 saat sınırı yok, saati gelmemiş olması yeter ----

    [Fact]
    public void AdminDegistirebilir_BirSaatKalsaBile_Evet()
    {
        Assert.True(RandevuServisi.AdminDegistirebilir(RandevuKur(RandevuDurumu.Onaylandi, TimeSpan.FromHours(1))));
    }

    [Fact]
    public void AdminDegistirebilir_SaatiGecmisse_Hayir()
    {
        Assert.False(RandevuServisi.AdminDegistirebilir(RandevuKur(RandevuDurumu.Onaylandi, TimeSpan.FromHours(-1))));
    }

    [Fact]
    public void AdminDegistirebilir_ReddedilmisRandevu_Hayir()
    {
        Assert.False(RandevuServisi.AdminDegistirebilir(RandevuKur(RandevuDurumu.Reddedildi, TimeSpan.FromDays(2))));
    }

    // ---- Silinebilir: tamamlanmış (muayene notlu) randevu tıbbi geçmiştir, silinmez ----

    [Theory]
    [InlineData(RandevuDurumu.Bekliyor)]
    [InlineData(RandevuDurumu.Onaylandi)]
    [InlineData(RandevuDurumu.Reddedildi)]
    [InlineData(RandevuDurumu.IptalEdildi)]
    public void Silinebilir_NotsuzRandevu_Evet(RandevuDurumu durum)
    {
        Assert.True(RandevuServisi.Silinebilir(RandevuKur(durum, TimeSpan.FromDays(1))));
    }

    [Fact]
    public void Silinebilir_TamamlanmisRandevu_Hayir()
    {
        Assert.False(RandevuServisi.Silinebilir(RandevuKur(RandevuDurumu.Tamamlandi, TimeSpan.FromDays(-1), "Kontrol yapıldı.")));
    }

    [Fact]
    public void Silinebilir_MuayeneNotuVarsa_DurumaBakmadanHayir()
    {
        Assert.False(RandevuServisi.Silinebilir(RandevuKur(RandevuDurumu.Onaylandi, TimeSpan.FromDays(-1), "Kontrol yapıldı.")));
    }

    // ---- Tamamlanabilir: onaylı ve saati gelmiş ----

    [Fact]
    public void Tamamlanabilir_SaatiGelmisOnayliRandevu_Evet()
    {
        Assert.True(RandevuServisi.Tamamlanabilir(RandevuKur(RandevuDurumu.Onaylandi, TimeSpan.FromMinutes(-10))));
    }

    [Fact]
    public void Tamamlanabilir_SaatiGelmemisse_Hayir()
    {
        Assert.False(RandevuServisi.Tamamlanabilir(RandevuKur(RandevuDurumu.Onaylandi, TimeSpan.FromHours(1))));
    }

    [Fact]
    public void Tamamlanabilir_OnaylanmamisRandevu_Hayir()
    {
        Assert.False(RandevuServisi.Tamamlanabilir(RandevuKur(RandevuDurumu.Bekliyor, TimeSpan.FromMinutes(-10))));
    }

    // ---- YaklasanMi: onaylı, başlamamış, 24 saatten az kalmış ----

    [Fact]
    public void YaklasanMi_24SaatIcindekiOnayliRandevu_Evet()
    {
        Assert.True(RandevuServisi.YaklasanMi(RandevuKur(RandevuDurumu.Onaylandi, TimeSpan.FromHours(2))));
        Assert.True(RandevuServisi.YaklasanMi(RandevuKur(RandevuDurumu.Onaylandi, SinirAlti)));
    }

    [Fact]
    public void YaklasanMi_24SaattenFazlaVarsa_Hayir()
    {
        Assert.False(RandevuServisi.YaklasanMi(RandevuKur(RandevuDurumu.Onaylandi, SinirUstu)));
    }

    [Fact]
    public void YaklasanMi_BekleyenRandevu_Hayir()
    {
        Assert.False(RandevuServisi.YaklasanMi(RandevuKur(RandevuDurumu.Bekliyor, TimeSpan.FromHours(2))));
    }

    [Fact]
    public void YaklasanMi_BaslamisRandevu_Hayir()
    {
        Assert.False(RandevuServisi.YaklasanMi(RandevuKur(RandevuDurumu.Onaylandi, TimeSpan.FromMinutes(-5))));
    }

    // Yaklaşan randevu ile iptal edilebilir randevu birbirini tamamlar: uyarı çıkınca iptal kapanır.
    [Fact]
    public void YaklasanMi_VeIptalEdilebilir_AyniAnDaDogruOlmaz()
    {
        foreach (var kalan in new[] { TimeSpan.FromHours(2), SinirAlti, SinirUstu, TimeSpan.FromDays(3) })
        {
            var r = RandevuKur(RandevuDurumu.Onaylandi, kalan);
            Assert.NotEqual(RandevuServisi.YaklasanMi(r), RandevuServisi.IptalEdilebilir(r));
        }
    }
}
