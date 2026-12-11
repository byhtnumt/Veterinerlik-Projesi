using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

// Veteriner ekleme/düzenleme formu: hekim bilgisi + giriş hesabı + uzmanlıklar + hizmetler + haftalık plan tek formda.
public class VeterinerFormViewModel : IValidatableObject
{
    // Boşsa yeni kayıt.
    public int? Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50)]
    public string Soyad { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Unvan")]
    public string? Unvan { get; set; }

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yazın.")]
    [Display(Name = "Giriş e-postası")]
    public string Email { get; set; } = string.Empty;

    // Eklerken zorunlu; düzenlerken boş bırakılırsa şifre değişmez.
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    public List<int> UzmanlikIdleri { get; set; } = [];
    public List<int> HizmetIdleri { get; set; } = [];
    public List<CalismaGunu> CalismaGunleri { get; set; } = [];

    // Yalnızca ekranda onay kutularını çizmek için; formdan gelmez, doğrulanmaz.
    [ValidateNever] public List<Uzmanlik> TumUzmanliklar { get; set; } = [];
    [ValidateNever] public List<Hizmet> TumHizmetler { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Id is null && string.IsNullOrWhiteSpace(Sifre))
            yield return new ValidationResult("Yeni hekimin giriş hesabı için şifre zorunludur.", [nameof(Sifre)]);
        if (!CalismaGunleri.Any(g => g.Calisiyor))
            yield return new ValidationResult("En az bir çalışma günü seçin.");
    }
}

// Haftalık plandaki tek satır: "Pazartesi, çalışıyor, 09:00 - 17:00".
public class CalismaGunu : IValidatableObject
{
    public DayOfWeek Gun { get; set; }
    public bool Calisiyor { get; set; }

    [Required(ErrorMessage = "Saat zorunludur.")]
    public TimeOnly Baslangic { get; set; } = new(9, 0);

    [Required(ErrorMessage = "Saat zorunludur.")]
    public TimeOnly Bitis { get; set; } = new(17, 0);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Calisiyor && Bitis <= Baslangic)
            yield return new ValidationResult("Bitiş saati başlangıçtan sonra olmalıdır.", [nameof(Bitis)]);
    }
}
