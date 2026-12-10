using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;

namespace VetKlinik.Yardimcilar;

// Ekranda gösterilen para, gün ve saatleri Türkçe biçimde yazar.
public static class Bicim
{
    // Değiştirilmemiş Türkçe kültür: binlik ayırıcı nokta, ondalık ayırıcı virgül (1.500,00).
    public static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    // \u00A0 bölünmez boşluktur: "₺" işareti tutardan ayrılıp alt satıra düşmesin.
    public static string TL(decimal tutar) => tutar.ToString("N2", Turkce) + "\u00A0₺";

    public static string GunAdi(DayOfWeek gun) => Turkce.DateTimeFormat.GetDayName(gun);

    public static string Saat(TimeOnly saat) => saat.ToString("HH:mm");

    public static string Tarih(DateOnly tarih) => tarih.ToString("d MMMM yyyy", Turkce);

    // Enum değerinin [Display(Name)] adı; yoksa kendi adı. Örnek: HayvanTuru.Kopek -> "Köpek".
    public static string Ad(Enum deger) =>
        deger.GetType().GetField(deger.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? deger.ToString();

    // Yaş: 1 yaşından küçükse ay olarak. Örnek: "3 yaş", "5 aylık".
    public static string Yas(DateOnly dogum, DateOnly bugun)
    {
        var ay = (bugun.Year - dogum.Year) * 12 + bugun.Month - dogum.Month - (bugun.Day < dogum.Day ? 1 : 0);
        if (ay < 1) return "1 aydan küçük";
        return ay < 12 ? $"{ay} aylık" : $"{ay / 12} yaş";
    }

    public static DateOnly Bugun => DateOnly.FromDateTime(DateTime.Now);

    // Pazartesi'den başlayan hafta (DayOfWeek Pazar'dan başlar).
    public static readonly DayOfWeek[] Hafta =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    ];
}
