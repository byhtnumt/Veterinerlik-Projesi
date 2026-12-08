using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VetKlinik.Models;

// Bir üyenin (hayvan sahibinin) kayıtlı evcil hayvanı. Bir üyenin birden fazla hayvanı olabilir.
public class EvcilHayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Display(Name = "Türü")]
    public HayvanTuru Tur { get; set; }

    [StringLength(50)]
    [Display(Name = "Irkı")]
    public string? Irk { get; set; }

    [Display(Name = "Doğum tarihi")]
    public DateOnly DogumTarihi { get; set; }

    [Precision(5, 2)]
    [Range(0.01, 500, ErrorMessage = "Kilo 0,01 ile 500 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    // İsteğe bağlı fotoğraf: wwwroot altındaki dosyanın yolu.
    [StringLength(250)]
    public string? FotografYolu { get; set; }

    // Hayvanın sahibi (AspNetUsers tablosundaki Id). Yetki kontrolü bu alanla yapılır:
    // bir üye yalnızca SahipId'si kendi Id'si olan hayvanları görebilir.
    [Required]
    public string SahipId { get; set; } = string.Empty;
    public Kullanici? Sahip { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
