using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Evcil hayvanın aşı karnesindeki bir satır.
public class AsiKaydi : IValidatableObject
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Aşı adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [Display(Name = "Yapıldığı tarih")]
    public DateOnly YapildigiTarih { get; set; }

    // Tek dozluk aşılarda boş kalabilir.
    [Display(Name = "Sonraki doz tarihi")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    // Karnede gösterilecek durum: sonraki doz tarihine göre.
    public AsiDozDurumu DozDurumu(DateOnly bugun)
    {
        if (SonrakiDozTarihi is null) return AsiDozDurumu.TekDoz;
        if (SonrakiDozTarihi < bugun) return AsiDozDurumu.Gecikti;
        if (SonrakiDozTarihi <= bugun.AddDays(30)) return AsiDozDurumu.Yaklasiyor;
        return AsiDozDurumu.Planlandi;
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SonrakiDozTarihi is not null && SonrakiDozTarihi <= YapildigiTarih)
            yield return new ValidationResult("Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.", [nameof(SonrakiDozTarihi)]);
    }
}

public enum AsiDozDurumu
{
    TekDoz,       // sonraki doz yok
    Planlandi,    // sonraki doz 30 günden sonra
    Yaklasiyor,   // sonraki doz 30 gün içinde
    Gecikti       // sonraki doz tarihi geçti
}
