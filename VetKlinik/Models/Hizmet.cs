using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VetKlinik.Models;

// Klinikte verilen hizmet: muayene, aşı, kısırlaştırma...
public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Hizmet adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    // Randevu çakışması hesaplanırken bu süre kullanılır.
    [Required(ErrorMessage = "Süre zorunludur.")]
    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; }

    [Precision(10, 2)]
    [Required(ErrorMessage = "Ücret zorunludur.")]
    [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100.000 TL arasında olmalıdır.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    // Bu hizmeti verebilen hekimler (çoktan çoğa).
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
