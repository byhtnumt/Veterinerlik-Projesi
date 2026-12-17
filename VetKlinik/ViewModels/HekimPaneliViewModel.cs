using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class HekimPaneliViewModel
{
    public required Veteriner Hekim { get; init; }
    public DateOnly Gun { get; init; }
    public CalismaSaati? GununCalismasi { get; init; }
    public required Klinik Klinik { get; init; }                  // haftalık saat tablosunun altındaki "klinik açık saatleri" notu için
    public List<Randevu> Bekleyenler { get; init; } = [];      // onay bekleyen (gelecek) randevular
    public List<Randevu> NotBekleyenler { get; init; } = [];   // saati geçmiş, henüz tamamlanmamış onaylı randevular
    public List<Randevu> Ajanda { get; init; } = [];           // seçilen günün randevuları
}
