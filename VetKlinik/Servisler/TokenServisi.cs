using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using VetKlinik.Models;

namespace VetKlinik.Servisler;

// JWT ayarları (appsettings.json "Jwt" bölümü). İmza anahtarı depoda değil, User Secrets'ta durur.
public class JwtAyarlari
{
    public string Yayinci { get; set; } = "VetKlinik";
    public string Hedef { get; set; } = "VetKlinik";
    public int SureDakika { get; set; } = 120;
    public string? Anahtar { get; set; }

    // Anahtar ayarlanmamışsa (örneğin projeyi ilk kez çalıştıran biri) her açılışta rastgele bir anahtar üretilir:
    // uygulama yine çalışır, yalnızca yeniden başlatınca eski token'lar geçersiz olur.
    public SymmetricSecurityKey ImzaAnahtari { get; private set; } = null!;

    public void AnahtariHazirla(ILogger? gunluk = null)
    {
        byte[] baytlar;
        if (string.IsNullOrWhiteSpace(Anahtar))
        {
            baytlar = RandomNumberGenerator.GetBytes(64);
            gunluk?.LogWarning("Jwt:Anahtar ayarlı değil; geçici bir imza anahtarı üretildi.");
        }
        else
        {
            baytlar = Encoding.UTF8.GetBytes(Anahtar);
            if (baytlar.Length < 32)
                throw new InvalidOperationException("Jwt:Anahtar en az 32 karakter olmalıdır.");
        }
        ImzaAnahtari = new SymmetricSecurityKey(baytlar);
    }
}

// Giriş yapan kullanıcıya imzalı bir token üretir. Token kullanıcının Id'sini ve rollerini taşır;
// API her istekte imzayı doğrular, kullanıcıyı token'dan tanır (veritabanına oturum yazılmaz).
public class TokenServisi(JwtAyarlari ayarlar)
{
    public (string Token, DateTime GecerlilikSonu) Olustur(Kullanici kullanici, IList<string> roller)
    {
        var talepler = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, kullanici.Id),        // kullanıcının Id'si
            new(JwtRegisteredClaimNames.Email, kullanici.Email!),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        talepler.AddRange(roller.Select(r => new Claim("role", r)));

        var bitis = DateTime.UtcNow.AddMinutes(ayarlar.SureDakika);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(talepler),
            Issuer = ayarlar.Yayinci,
            Audience = ayarlar.Hedef,
            Expires = bitis,
            SigningCredentials = new SigningCredentials(ayarlar.ImzaAnahtari, SecurityAlgorithms.HmacSha256)
        });
        return (token, bitis);
    }
}
