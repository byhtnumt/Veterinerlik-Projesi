using VetKlinik.Servisler;

namespace VetKlinik.ViewModels;

// Admin ciro raporu sayfası: seçilen tarih aralığı, rapor satırları ve varsa hata mesajı tek modelde taşınır.
public class RaporViewModel
{
    public DateOnly? Baslangic { get; init; }
    public DateOnly? Bitis { get; init; }
    public List<HizmetRaporSatiri> Satirlar { get; init; } = [];
    public string? Hata { get; init; }

    // Tablonun alt satırındaki toplamlar (LINQ Sum).
    public int ToplamRandevu => Satirlar.Sum(s => s.ToplamRandevu);
    public int ToplamTamamlanan => Satirlar.Sum(s => s.Tamamlanan);
    public decimal ToplamCiro => Satirlar.Sum(s => s.Ciro);
}
