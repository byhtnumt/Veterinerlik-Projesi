using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Hekimin haftalık çalışma planındaki bir gün: örneğin Pazartesi 09:00-17:00.
// Randevu yalnızca bu aralıklara alınabilir.
public class CalismaSaati : IValidatableObject
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly Baslangic { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly Bitis { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Bitis <= Baslangic)
            yield return new ValidationResult("Bitiş saati başlangıç saatinden sonra olmalıdır.", [nameof(Bitis)]);
    }
}
