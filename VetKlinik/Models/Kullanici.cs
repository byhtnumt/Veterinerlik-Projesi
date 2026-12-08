using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

// Identity'nin hazır kullanıcı sınıfına (e-posta, şifre özeti, telefon...) ad ve soyad ekliyoruz.
// Üye, veteriner ve admin hesapları bu tabloda (AspNetUsers) durur; hangisi olduğunu rolü belirler.
public class Kullanici : IdentityUser
{
    [Required]
    [StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string Soyad { get; set; } = string.Empty;

    public string TamAd => $"{Ad} {Soyad}";
}
