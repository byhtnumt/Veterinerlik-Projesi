using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinik.Models;

// Klinikte çalışan hekim. Giriş hesabı Identity'de durur; KullaniciId ile ona bağlanır.
public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50)]
    public string Soyad { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Unvan")]
    public string? Unvan { get; set; }

    // Hekimin giriş hesabı (AspNetUsers tablosundaki Id). Hesap sonradan bağlanabilsin diye boş olabilir.
    public string? KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    // Veritabanında sütun değil; ekranda göstermek için.
    [NotMapped]
    [Display(Name = "Hekim")]
    public string TamAd => $"{Unvan} {Ad} {Soyad}".Trim();

    public ICollection<Uzmanlik> Uzmanliklar { get; set; } = new List<Uzmanlik>();
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<CalismaSaati> CalismaSaatleri { get; set; } = new List<CalismaSaati>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
