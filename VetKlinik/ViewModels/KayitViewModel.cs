using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

public class KayitViewModel
{
    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50, ErrorMessage = "Soyad en fazla 50 karakter olabilir.")]
    public string Soyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yazın.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    // 05xx xxx xx xx biçimi; boşluklar serbest.
    [Required(ErrorMessage = "Telefon zorunludur.")]
    [RegularExpression(@"^0?5\d{2}\s?\d{3}\s?\d{2}\s?\d{2}$", ErrorMessage = "Telefonu 05xx xxx xx xx biçiminde yazın.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [Compare(nameof(Sifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre (tekrar)")]
    public string SifreTekrar { get; set; } = string.Empty;
}
