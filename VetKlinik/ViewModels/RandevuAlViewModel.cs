using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class RandevuAlViewModel
{
    [Required(ErrorMessage = "Hayvanınızı seçin.")]
    [Display(Name = "Evcil hayvanınız")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Hekim seçin.")]
    [Display(Name = "Hekim")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Gün seçin.")]
    [Display(Name = "Gün")]
    public DateOnly? Gun { get; set; }

    [Required(ErrorMessage = "Boş saatlerden birini seçin.")]
    public TimeOnly? Saat { get; set; }

    // Açılır listeler için; formdan gelmez.
    [ValidateNever] public List<EvcilHayvan> Hayvanlar { get; set; } = [];
    [ValidateNever] public List<Hizmet> Hizmetler { get; set; } = [];
}
