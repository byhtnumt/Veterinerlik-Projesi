using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class MuayeneNotuViewModel
{
    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(2000, ErrorMessage = "Not en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene notu")]
    public string MuayeneNotu { get; set; } = string.Empty;

    // Ekranda randevu bilgisini göstermek için; formdan gelmez.
    [ValidateNever] public Randevu? Randevu { get; set; }
}
