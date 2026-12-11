using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VetKlinik.Models;
using VetKlinik.Servisler;

namespace VetKlinik.ViewModels;

// Evcil hayvan ekleme/düzenleme formu. SahipId formda yok: sahibi her zaman giriş yapmış kullanıcıdır.
public class EvcilHayvanFormViewModel : IValidatableObject
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    // Boş seçenekle başlasın diye nullable; [EnumDataType] listede olmayan bir değeri reddeder.
    [Required(ErrorMessage = "Türü seçin.")]
    [EnumDataType(typeof(HayvanTuru), ErrorMessage = "Geçersiz tür.")]
    [Display(Name = "Türü")]
    public HayvanTuru? Tur { get; set; }

    [StringLength(50, ErrorMessage = "Irk en fazla 50 karakter olabilir.")]
    [Display(Name = "Irkı")]
    public string? Irk { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [Display(Name = "Doğum tarihi")]
    public DateOnly? DogumTarihi { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.01, 500, ErrorMessage = "Kilo 0,01 ile 500 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? Kilo { get; set; }

    [Display(Name = "Fotoğraf")]
    public IFormFile? Fotograf { get; set; }

    [Display(Name = "Fotoğrafı kaldır")]
    public bool FotografiKaldir { get; set; }

    // Düzenlerken mevcut fotoğrafı göstermek için; formdan alınmaz.
    [ValidateNever]
    public string? MevcutFotografYolu { get; set; }

    // Doğum tarihi kuralı servisle ortak (API de aynı kuralı kullanır).
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EvcilHayvanServisi.DogumTarihiHatasi(DogumTarihi) is string hata)
            yield return new ValidationResult(hata, [nameof(DogumTarihi)]);
    }

    // Doğrulama geçtikten sonra servise verilecek bilgi.
    public EvcilHayvanBilgisi Bilgi() => new(Ad, Tur!.Value, Irk, DogumTarihi!.Value, Kilo!.Value);
}
