namespace VetKlinik.Servisler;

// Evcil hayvan fotoğraflarını wwwroot/uploads/hayvanlar klasörüne kaydeder ve siler.
public class FotografServisi(IWebHostEnvironment ortam)
{
    private const long EnBuyukBoyut = 2 * 1024 * 1024; // 2 MB
    private const string Klasor = "/uploads/hayvanlar/";

    // Dosya uzantısına güvenmiyoruz: dosyanın ilk baytları gerçekten resim mi diye bakıyoruz ("sihirli sayılar").
    // Böylece adı .jpg yapılmış bir program ya da HTML dosyası yüklenemez.
    private static readonly Dictionary<string, Func<byte[], bool>> Imzalar = new()
    {
        [".jpg"] = b => b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF,
        [".jpeg"] = b => b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF,
        [".png"] = b => b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47,
        [".webp"] = b => b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P'
    };

    // Başarılıysa (yol, null), değilse (null, hata mesajı) döner.
    public async Task<(string? Yol, string? Hata)> KaydetAsync(IFormFile dosya)
    {
        if (dosya.Length == 0)
            return (null, "Fotoğraf dosyası boş.");
        if (dosya.Length > EnBuyukBoyut)
            return (null, "Fotoğraf en fazla 2 MB olabilir.");

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!Imzalar.TryGetValue(uzanti, out var imzaUyuyor))
            return (null, "Yalnızca JPG, PNG veya WebP yükleyebilirsiniz.");

        var bas = new byte[12];
        await using (var akis = dosya.OpenReadStream())
        {
            if (await akis.ReadAtLeastAsync(bas, bas.Length, throwOnEndOfStream: false) < bas.Length || !imzaUyuyor(bas))
                return (null, "Dosya geçerli bir resim değil.");
        }

        // Kullanıcının verdiği dosya adını kullanmıyoruz: rastgele (GUID) bir ad hem çakışmayı hem "../" gibi hileleri önler.
        var ad = Guid.NewGuid().ToString("N") + uzanti;
        var klasor = Path.Combine(ortam.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(klasor);

        await using (var hedef = File.Create(Path.Combine(klasor, ad)))
            await dosya.CopyToAsync(hedef);

        return (Klasor + ad, null);
    }

    public void Sil(string? yol)
    {
        // Yalnızca kendi klasörümüzdeki dosyaları silebilir.
        if (string.IsNullOrEmpty(yol) || !yol.StartsWith(Klasor))
            return;
        var tamYol = Path.Combine(ortam.WebRootPath, "uploads", "hayvanlar", Path.GetFileName(yol));
        if (File.Exists(tamYol))
            File.Delete(tamYol);
    }
}
