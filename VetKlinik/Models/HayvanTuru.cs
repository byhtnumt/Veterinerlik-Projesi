using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Sabit tür listesi. [Display] adı açılır listede ve ekranda görünür.
public enum HayvanTuru
{
    Kedi,
    [Display(Name = "Köpek")] Kopek,
    [Display(Name = "Kuş")] Kus,
    [Display(Name = "Tavşan")] Tavsan,
    Kemirgen,
    [Display(Name = "Sürüngen")] Surungen,
    [Display(Name = "Diğer")] Diger
}
