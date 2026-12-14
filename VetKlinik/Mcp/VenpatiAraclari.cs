using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Servisler;
using VetKlinik.Yardimcilar;

namespace VetKlinik.Mcp;

// MCP (Model Context Protocol) araçları: bir yapay zekâ asistanı (Claude vb.) bu metotları "araç" olarak görür ve çağırır.
// [Description] metinleri asistana aracın ne işe yaradığını ve parametrelerin ne olduğunu anlatır.
//
// Güvenlik: /mcp uç noktası yalnızca geçerli JWT'si olan Üye'ye açıktır (Program.cs, "McpUye" politikası).
// Kullanıcının Id'si token'dan okunur; araçlar REST API ile aynı servisleri kullanır, bu yüzden
// asistan yalnızca bu üyenin hayvanlarını ve randevularını görebilir ve değiştirebilir.
[McpServerToolType]
public class VenpatiAraclari(
    IHttpContextAccessor http,
    EvcilHayvanServisi hayvanlar,
    AsiServisi asilar,
    VeterinerServisi veterinerler,
    RandevuServisi randevular)
{
    // Araç yanıtlarının JSON biçimi: enum'lar adıyla ("Bekliyor"), Türkçe harfler kaçışsız.
    // SDK'nın kendi ayarlarından türetilir (camelCase alan adları ve tür çözümleyici oradan gelir).
    public static readonly JsonSerializerOptions Json = new(McpJsonUtilities.DefaultOptions)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    private string KullaniciId =>
        http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new McpException("Kimlik doğrulanamadı.");

    // Başarılı yanıt: veri JSON metni olarak döner.
    private static CallToolResult Tamam(object veri) =>
        new() { Content = [new TextContentBlock { Text = JsonSerializer.Serialize(veri, Json) }] };

    // İş kuralı hatası (saat dolu, hayvan bulunamadı...): isError ile Türkçe mesaj.
    // Asistan mesajı okur ve kullanıcıya açıklar ya da başka bir saat dener.
    private static CallToolResult Hata(string mesaj) =>
        new() { IsError = true, Content = [new TextContentBlock { Text = mesaj }] };

    [McpServerTool(Name = "hayvanlarim", Title = "Evcil hayvanlarım", ReadOnly = true, Idempotent = true)]
    [Description("Giriş yapan üyenin kayıtlı evcil hayvanlarını id'leriyle listeler. Randevu almadan önce hayvanın id'sini bulmak için kullanın.")]
    public async Task<CallToolResult> Hayvanlarim()
    {
        var bugun = Bicim.Bugun;
        var liste = await hayvanlar.SahibininHayvanlari(KullaniciId).OrderBy(e => e.Ad).ToListAsync();
        return Tamam(liste.Select(e => new
        {
            e.Id, e.Ad, Tur = Bicim.Ad(e.Tur), e.Irk, e.DogumTarihi, Yas = Bicim.Yas(e.DogumTarihi, bugun), e.Kilo
        }));
    }

    [McpServerTool(Name = "hekimler_ve_hizmetler", Title = "Hekimler ve hizmetler", ReadOnly = true, Idempotent = true)]
    [Description("Klinikteki hizmetleri (süre, ücret) ve her hekimin verdiği hizmetleri, uzmanlıklarını ve haftalık çalışma planını döner. " +
                 "uygun_saatler ve randevu_olustur için gereken hekim ve hizmet id'leri buradan alınır.")]
    public async Task<CallToolResult> HekimlerVeHizmetler(
        [Description("İsteğe bağlı: yalnızca bu hizmeti veren hekimler.")] int? hizmetId = null)
    {
        var hizmetListesi = await veterinerler.HizmetlerAsync();
        var hekimListesi = await veterinerler.Ara(hizmetId: hizmetId).ToListAsync();
        return Tamam(new
        {
            Hizmetler = hizmetListesi.Select(HizmetDto.Olustur),
            Hekimler = hekimListesi.Select(v => new
            {
                v.Id, AdSoyad = v.TamAd,
                Uzmanliklar = v.Uzmanliklar.Select(u => u.Ad),
                Hizmetler = v.Hizmetler.Select(h => new { h.Id, h.Ad }),
                CalismaPlani = Bicim.Hafta
                    .SelectMany(g => v.CalismaSaatleri.Where(c => c.Gun == g))
                    .Select(c => $"{Bicim.GunAdi(c.Gun)} {Bicim.Saat(c.Baslangic)}-{Bicim.Saat(c.Bitis)}")
            })
        });
    }

    [McpServerTool(Name = "uygun_saatler", Title = "Boş randevu saatleri", ReadOnly = true, Idempotent = true)]
    [Description("Bir hekimin seçilen gün ve hizmet için boş başlangıç saatlerini (15 dakikada bir, HH:mm) döner. " +
                 "Hizmet süresi, hekimin çalışma saatleri ve diğer randevular hesaba katılır. Randevu en fazla 30 gün sonrasına alınabilir.")]
    public async Task<CallToolResult> UygunSaatler(
        [Description("Hekim id'si (hekimler_ve_hizmetler aracından).")] int veterinerId,
        [Description("Hizmet id'si.")] int hizmetId,
        [Description("Gün, yyyy-MM-dd biçiminde, örnek: 2026-12-07.")] string gun)
    {
        if (GunuOku(gun) is not DateOnly tarih)
            return Hata("gun yyyy-MM-dd biçiminde olmalıdır, örnek: 2026-12-07.");

        var sonuc = await randevular.UygunSaatleriSorgulaAsync(veterinerId, hizmetId, tarih);
        if (!sonuc.Basarili)
            return Hata(sonuc.Hata!);

        var saatler = sonuc.Deger!.Saatler;
        return Tamam(new
        {
            Gun = tarih, GunAdi = Bicim.GunAdi(tarih.DayOfWeek), sonuc.Deger.SureDakika,
            Saatler = saatler.Select(Bicim.Saat),
            Not = saatler.Count == 0 ? "Bu gün boş saat yok (hekim çalışmıyor olabilir veya tüm saatler dolu)." : null
        });
    }

    [McpServerTool(Name = "asi_takvimi", Title = "Aşı takvimi", ReadOnly = true, Idempotent = true)]
    [Description("Üyenin tüm hayvanları için önümüzdeki günlerde yapılması gereken ve tarihi geçmiş (gecikmiş) aşı dozlarını, tarihe göre sıralı döner. " +
                 "KalanGun negatifse doz gecikmiştir.")]
    public async Task<CallToolResult> AsiTakvimi(
        [Description("Kaç gün ileriye bakılacağı (1-365).")] int gun = 60)
    {
        if (gun is < 1 or > 365)
            return Hata("gun 1 ile 365 arasında olmalıdır.");
        var takvim = await asilar.TakvimAsync(KullaniciId, gun);
        return Tamam(takvim.Select(AsiTakvimiDto.Olustur));
    }

    [McpServerTool(Name = "randevularim", Title = "Randevularım", ReadOnly = true, Idempotent = true)]
    [Description("Üyenin randevularını (hayvan, hekim, hizmet, saat, durum, hekim notu) listeler.")]
    public async Task<CallToolResult> Randevularim(
        [Description("İsteğe bağlı durum filtresi: Bekliyor, Onaylandi, Reddedildi, Tamamlandi, IptalEdildi.")] RandevuDurumu? durum = null,
        [Description("true ise yalnızca bugün ve sonrası.")] bool yalnizcaGelecek = false)
    {
        var sorgu = randevular.UyeninRandevulari(KullaniciId);
        if (durum is not null)
            sorgu = sorgu.Where(r => r.Durum == durum);
        if (yalnizcaGelecek)
        {
            var bugun = Bicim.Bugun.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= bugun);
        }
        var liste = await sorgu.OrderBy(r => r.BaslangicZamani).ToListAsync();
        return Tamam(liste.Select(RandevuDto.Olustur));
    }

    [McpServerTool(Name = "randevu_olustur", Title = "Randevu oluştur", Destructive = false, Idempotent = false)]
    [Description("Üyenin hayvanı için randevu oluşturur; randevu 'Bekliyor' durumunda başlar, hekim onaylar. " +
                 "Saat önce uygun_saatler ile alınmış boş saatlerden biri olmalıdır. Kullanıcıdan onay almadan çağırmayın.")]
    public async Task<CallToolResult> RandevuOlustur(
        [Description("Hayvan id'si (hayvanlarim aracından).")] int evcilHayvanId,
        [Description("Hekim id'si.")] int veterinerId,
        [Description("Hizmet id'si.")] int hizmetId,
        [Description("Gün, yyyy-MM-dd.")] string gun,
        [Description("Başlangıç saati, HH:mm, örnek: 10:30.")] string saat)
    {
        if (GunuOku(gun) is not DateOnly tarih)
            return Hata("gun yyyy-MM-dd biçiminde olmalıdır, örnek: 2026-12-07.");
        if (!TimeOnly.TryParseExact(saat, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangicSaati))
            return Hata("saat HH:mm biçiminde olmalıdır, örnek: 10:30.");

        // Sitedeki "Randevu al" formuyla aynı servis metodu: sahiplik, uygun saat ve eşzamanlılık kontrolleri orada.
        var sonuc = await randevular.OlusturAsync(KullaniciId, evcilHayvanId, veterinerId, hizmetId, tarih.ToDateTime(baslangicSaati));
        if (!sonuc.Basarili)
            return Hata(sonuc.Hata!);

        var randevu = await randevular.UyeninRandevulari(KullaniciId).FirstAsync(r => r.Id == sonuc.Deger!.Id);
        return Tamam(RandevuDto.Olustur(randevu));
    }

    [McpServerTool(Name = "randevu_iptal", Title = "Randevu iptal et", Destructive = true, Idempotent = true)]
    [Description("Üyenin bekleyen veya onaylanmış randevusunu iptal eder. Randevuya 24 saatten az kaldıysa iptal edilemez. Kullanıcıdan onay almadan çağırmayın.")]
    public async Task<CallToolResult> RandevuIptal(
        [Description("Randevu id'si (randevularim aracından).")] int randevuId)
    {
        var sonuc = await randevular.IptalEtAsync(KullaniciId, randevuId);
        return sonuc.Basarili ? Tamam(new { Mesaj = $"{randevuId} numaralı randevu iptal edildi." }) : Hata(sonuc.Hata!);
    }

    private static DateOnly? GunuOku(string gun) =>
        DateOnly.TryParseExact(gun, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var tarih) ? tarih : null;
}
