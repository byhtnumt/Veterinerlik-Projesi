using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers.Api;

// [ApiController]: model doğrulaması başarısızsa action çalışmadan otomatik 400 (ValidationProblemDetails) döner.
[ApiController]
[Produces("application/json")]
public abstract class ApiTemelController : ControllerBase
{
    // Servis sonucunu doğru HTTP durum koduna çevirir; hata gövdesi standart ProblemDetails (RFC 9457) biçimindedir.
    protected ObjectResult HataYaniti(IslemSonucu sonuc) => sonuc.Tur switch
    {
        SonucTuru.Bulunamadi => Problem(detail: sonuc.Hata, statusCode: StatusCodes.Status404NotFound, title: "Bulunamadı"),
        SonucTuru.Cakisma => Problem(detail: sonuc.Hata, statusCode: StatusCodes.Status409Conflict, title: "Çakışma"),
        _ => Problem(detail: sonuc.Hata, statusCode: StatusCodes.Status400BadRequest, title: "Geçersiz istek")
    };
}

// Üye uç noktaları: JWT ile giriş yapmış ve Uye rolündeki kullanıcı.
// Token yoksa ya da geçersizse 401, rolü Uye değilse 403 döner. Çerezle (site oturumu) çağrılamaz.
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = Roller.Uye)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public abstract class UyeApiController : ApiTemelController
{
    // Kullanıcının Id'si token'ın içinden okunur; istekte gönderilen hiçbir id'ye güvenilmez.
    protected string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
}
