using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;
using VetKlinik.Servisler;

namespace VetKlinik.Dtos;

// DTO (veri aktarım nesnesi): API'nin dışarıya verdiği ve dışarıdan aldığı veri.
// Entity'leri doğrudan döndürmüyoruz: SahipId, şifre özeti gibi iç alanlar sızmaz,
// ilişkiler sonsuz döngü oluşturmaz ve veritabanı değişse de API sözleşmesi sabit kalır.

// ---- Hesap ----
public class TokenIstekDto
{
    [Required(ErrorMessage = "E-posta zorunludur."), EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    public string Sifre { get; set; } = string.Empty;
}

public record TokenDto(string Token, DateTime GecerlilikSonuUtc, string AdSoyad, string[] Roller);

// ---- Hizmet ve hekim (herkese açık) ----
public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret)
{
    public static HizmetDto Olustur(Hizmet h) => new(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret);
}

public record CalismaGunuDto(DayOfWeek Gun, TimeOnly Baslangic, TimeOnly Bitis);

public record VeterinerDto(int Id, string AdSoyad, string? Unvan, string[] Uzmanliklar, HizmetOzetDto[] Hizmetler, CalismaGunuDto[] CalismaPlani)
{
    public static VeterinerDto Olustur(Veteriner v) => new(
        v.Id, $"{v.Ad} {v.Soyad}", v.Unvan,
        v.Uzmanliklar.Select(u => u.Ad).OrderBy(a => a).ToArray(),
        v.Hizmetler.OrderBy(h => h.Ad).Select(h => new HizmetOzetDto(h.Id, h.Ad)).ToArray(),
        v.CalismaSaatleri.OrderBy(c => ((int)c.Gun + 6) % 7).Select(c => new CalismaGunuDto(c.Gun, c.Baslangic, c.Bitis)).ToArray());
}

public record HizmetOzetDto(int Id, string Ad);

public record UygunSaatlerDto(int VeterinerId, int HizmetId, DateOnly Gun, int SureDakika, string[] Saatler);

// ---- Evcil hayvan ----
public record EvcilHayvanDto(int Id, string Ad, HayvanTuru Tur, string? Irk, DateOnly DogumTarihi, decimal Kilo, string? FotografUrl)
{
    public static EvcilHayvanDto Olustur(EvcilHayvan e) => new(e.Id, e.Ad, e.Tur, e.Irk, e.DogumTarihi, e.Kilo, e.FotografYolu);
}

// Ekleme ve güncelleme gövdesi. Fotoğraf API'den yüklenmez (sitedeki form kullanılır).
public class EvcilHayvanYazDto : IValidatableObject
{
    [Required(ErrorMessage = "Ad zorunludur."), StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur."), EnumDataType(typeof(HayvanTuru), ErrorMessage = "Geçersiz tür.")]
    public HayvanTuru? Tur { get; set; }

    [StringLength(50)]
    public string? Irk { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    public DateOnly? DogumTarihi { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur."), Range(0.01, 500, ErrorMessage = "Kilo 0,01 ile 500 kg arasında olmalıdır.")]
    public decimal? Kilo { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EvcilHayvanServisi.DogumTarihiHatasi(DogumTarihi) is string hata)
            yield return new ValidationResult(hata, [nameof(DogumTarihi)]);
    }

    public EvcilHayvanBilgisi Bilgi() => new(Ad, Tur!.Value, Irk, DogumTarihi!.Value, Kilo!.Value);
}

// ---- Aşı ----
public record AsiDto(int Id, string AsiAdi, DateOnly YapildigiTarih, DateOnly? SonrakiDozTarihi, AsiDozDurumu Durum)
{
    public static AsiDto Olustur(AsiKaydi a, DateOnly bugun) => new(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi, a.DozDurumu(bugun));
}

public record AsiTakvimiDto(int HayvanId, string HayvanAdi, int AsiKaydiId, string AsiAdi, DateOnly SonrakiDozTarihi, int KalanGun, AsiDozDurumu Durum)
{
    public static AsiTakvimiDto Olustur(AsiTakvimiSatiri s) => new(s.HayvanId, s.HayvanAdi, s.AsiKaydiId, s.AsiAdi, s.SonrakiDozTarihi, s.KalanGun, s.Durum);
}

// ---- Randevu ----
public record RandevuDto(
    int Id, int EvcilHayvanId, string EvcilHayvanAdi, int VeterinerId, string VeterinerAdi,
    int HizmetId, string HizmetAdi, DateTime Baslangic, DateTime Bitis, decimal Ucret,
    RandevuDurumu Durum, bool IptalEdilebilir, string? MuayeneNotu, string? RetNedeni)
{
    public static RandevuDto Olustur(Randevu r) => new(
        r.Id, r.EvcilHayvanId, r.EvcilHayvan!.Ad, r.VeterinerId, r.Veteriner!.TamAd,
        r.HizmetId, r.Hizmet!.Ad, r.BaslangicZamani, r.BitisZamani, r.Ucret,
        r.Durum, RandevuServisi.IptalEdilebilir(r), r.MuayeneNotu, r.RetNedeni);
}

// ---- Rapor (yalnızca Admin) ----
public record HizmetRaporSatiriDto(
    int HizmetId, string HizmetAdi, int ToplamRandevu, int Tamamlanan, int BekleyenVeOnayli, int IptalVeRet, decimal Ciro)
{
    public static HizmetRaporSatiriDto Olustur(HizmetRaporSatiri s) =>
        new(s.HizmetId, s.HizmetAdi, s.ToplamRandevu, s.Tamamlanan, s.BekleyenVeOnayli, s.IptalVeRet, s.Ciro);
}

// Raporun tamamı: seçilen aralık, hizmet satırları ve genel toplamlar.
public record HizmetRaporuDto(
    DateOnly? Baslangic, DateOnly? Bitis, int ToplamRandevu, decimal ToplamCiro, List<HizmetRaporSatiriDto> Hizmetler);

public class RandevuOlusturDto
{
    [Required(ErrorMessage = "Evcil hayvan zorunludur.")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hekim zorunludur.")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Hizmet zorunludur.")]
    public int? HizmetId { get; set; }

    /// <summary>Kliniğin yerel saatiyle başlangıç, örnek: 2026-12-07T10:30:00. Uygun saatlerden biri olmalı.</summary>
    [Required(ErrorMessage = "Başlangıç zamanı zorunludur.")]
    public DateTime? Baslangic { get; set; }
}
