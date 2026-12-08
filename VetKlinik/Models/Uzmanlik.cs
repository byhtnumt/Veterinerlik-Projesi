using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Hekim uzmanlık alanı: küçük hayvan, egzotik hayvan, cerrahi, dermatoloji...
public class Uzmanlik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Uzmanlık alanı")]
    public string Ad { get; set; } = string.Empty;

    // Bu uzmanlığa sahip hekimler (çoktan çoğa).
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
