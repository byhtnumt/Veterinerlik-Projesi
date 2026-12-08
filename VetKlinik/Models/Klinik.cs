using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Projede tek klinik var; bu tabloda tek satır tutulur (çalışma saatleri ve iletişim bilgisi).
public class Klinik : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Klinik adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Adres { get; set; }

    [Display(Name = "Açılış saati")]
    public TimeOnly AcilisSaati { get; set; }

    [Display(Name = "Kapanış saati")]
    public TimeOnly KapanisSaati { get; set; }

    // Birden fazla alanı birlikte kontrol eden kural: kapanış açılıştan sonra olmalı.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (KapanisSaati <= AcilisSaati)
            yield return new ValidationResult("Kapanış saati açılış saatinden sonra olmalıdır.", [nameof(KapanisSaati)]);
    }
}
