using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

// Profil sayfası iki ayrı formdan oluşur; her form ayrı action'a gider ve yalnızca kendi alanlarını doğrular.
// Sayfa modeli ikisini birlikte taşır. E-posta giriş bilgisi olduğu için değiştirilmez, yalnızca gösterilir.
public class ProfilViewModel
{
    public string Email { get; set; } = string.Empty;
    public ProfilBilgiFormu Bilgi { get; set; } = new();
    public SifreDegistirFormu Sifre { get; set; } = new();
}

// Kural ve mesajlar kayıt formuyla (KayitViewModel) aynı.
public class ProfilBilgiFormu
{
    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50, ErrorMessage = "Soyad en fazla 50 karakter olabilir.")]
    public string Soyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [RegularExpression(@"^0?5\d{2}\s?\d{3}\s?\d{2}\s?\d{2}$", ErrorMessage = "Telefonu 05xx xxx xx xx biçiminde yazın.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;
}

public class SifreDegistirFormu
{
    // Oturum açık bırakılmış bir bilgisayarda başkası şifreyi değiştiremesin diye mevcut şifre istenir.
    [Required(ErrorMessage = "Mevcut şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mevcut şifre")]
    public string MevcutSifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yeni şifre zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni şifre")]
    public string YeniSifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [Compare(nameof(YeniSifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni şifre (tekrar)")]
    public string YeniSifreTekrar { get; set; } = string.Empty;
}
