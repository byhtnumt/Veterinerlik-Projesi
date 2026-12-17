namespace VetKlinik.ViewModels;

// Admin üye listesi: arama metni, bulunan üyeler ve toplam üye sayısı tek modelde taşınır.
public class UyeListesiViewModel
{
    public string? Ara { get; init; }
    public List<UyeSatiri> Uyeler { get; init; } = [];
    public int ToplamUye { get; init; }
}

// Tablodaki bir satır. Entity (Kullanici) yerine yalnızca gösterilecek alanlar seçilir;
// şifre özeti, güvenlik damgası gibi Identity alanları sayfaya hiç taşınmaz.
public record UyeSatiri(string Ad, string Soyad, string? Email, string? Telefon, int HayvanSayisi, int RandevuSayisi)
{
    public string TamAd => $"{Ad} {Soyad}";
}
