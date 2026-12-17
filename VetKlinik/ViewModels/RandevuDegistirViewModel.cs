using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

// Randevunun hekimini, gününü ve saatini değiştirme formu (üye ve admin ortak).
// Formdan yalnızca hekim, gün ve saat gelir; hayvan ve hizmet değişmez.
public class RandevuDegistirViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hekim seçin.")]
    [Display(Name = "Hekim")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Gün seçin.")]
    [Display(Name = "Yeni gün")]
    public DateOnly? Gun { get; set; }

    [Required(ErrorMessage = "Boş saatlerden birini seçin.")]
    public TimeOnly? Saat { get; set; }

    // Ekranda gösterilen mevcut bilgiler; formdan gelmez, her istekte veritabanından yeniden okunur.
    [ValidateNever] public Randevu Randevu { get; set; } = null!;
}
