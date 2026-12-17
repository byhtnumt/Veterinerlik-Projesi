using VetKlinik.Models;

namespace VetKlinik.ViewModels;

// Ana sayfanın verisi: randevu formlarındaki hizmetler ve "Hekimlerimiz" bölümündeki hekimler (veritabanından).
public class AnaSayfaViewModel
{
    public List<Hizmet> Hizmetler { get; set; } = [];
    public List<Veteriner> Hekimler { get; set; } = [];
}
