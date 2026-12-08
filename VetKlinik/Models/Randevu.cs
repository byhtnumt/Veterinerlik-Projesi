using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace VetKlinik.Models;

// Veritabanında sayı olarak tutulur; [Display] adı ekranda görünür.
public enum RandevuDurumu
{
    Bekliyor = 0,                                    // Üye oluşturdu, onay bekliyor
    [Display(Name = "Onaylandı")] Onaylandi = 1,     // Admin veya ilgili hekim onayladı
    Reddedildi = 2,                                  // Admin veya ilgili hekim reddetti
    [Display(Name = "Tamamlandı")] Tamamlandi = 3,   // Muayene yapıldı, hekim notunu girdi
    [Display(Name = "İptal edildi")] IptalEdildi = 4 // Üye en geç 24 saat önce iptal etti
}

public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    // Randevu saatleri kliniğin yerel saatidir; saat dilimi bilgisi tutulmaz.
    [Column(TypeName = "timestamp without time zone")]
    [Display(Name = "Başlangıç")]
    public DateTime BaslangicZamani { get; set; }

    // Başlangıç + hizmet süresi. Çakışma sorgusu bu iki alanla yapılır.
    [Column(TypeName = "timestamp without time zone")]
    [Display(Name = "Bitiş")]
    public DateTime BitisZamani { get; set; }

    // Randevu alındığı andaki süre ve ücret. Hizmetin fiyatı sonradan değişse de eski randevu bozulmaz.
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; }

    [Precision(10, 2)]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    // Tamamlanan randevu için hekimin notu.
    [StringLength(2000)]
    [Display(Name = "Muayene notu")]
    public string? MuayeneNotu { get; set; }

    // Reddedilirse isteğe bağlı neden; üye "Randevularım"da görür.
    [StringLength(300)]
    [Display(Name = "Ret nedeni")]
    public string? RetNedeni { get; set; }

    // Kaydın oluşturulduğu an (UTC).
    public DateTime OlusturulmaZamani { get; set; } = DateTime.UtcNow;
}
