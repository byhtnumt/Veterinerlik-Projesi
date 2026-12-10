namespace VetKlinik.Servisler;

// Servis işlemlerinin sonucu. Türü, API'nin hangi HTTP durum kodunu döneceğini belirler:
// Tamam -> 200/201/204, Bulunamadi -> 404, Gecersiz -> 400, Cakisma -> 409.
// MVC sayfaları yalnızca Basarili ve Hata'ya bakar.
public enum SonucTuru { Tamam, Bulunamadi, Gecersiz, Cakisma }

public record IslemSonucu(SonucTuru Tur, string? Hata = null)
{
    public bool Basarili => Tur == SonucTuru.Tamam;

    public static readonly IslemSonucu Tamam = new(SonucTuru.Tamam);
    public static IslemSonucu Bulunamadi(string mesaj) => new(SonucTuru.Bulunamadi, mesaj);
    public static IslemSonucu Gecersiz(string mesaj) => new(SonucTuru.Gecersiz, mesaj);
    public static IslemSonucu Cakisma(string mesaj) => new(SonucTuru.Cakisma, mesaj);
}

// Başarılıysa oluşturulan/bulunan kaydı da taşıyan sürüm.
public record IslemSonucu<T>(SonucTuru Tur, string? Hata, T? Deger) : IslemSonucu(Tur, Hata)
{
    public static IslemSonucu<T> Tamamlandi(T deger) => new(SonucTuru.Tamam, null, deger);
    public static IslemSonucu<T> Hatali(IslemSonucu sonuc) => new(sonuc.Tur, sonuc.Hata, default);
}
