using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers.Api;

/// <summary>API için giriş: e-posta ve şifreyle JWT alınır.</summary>
[Tags("Hesap (token)")]
[Route("api/hesap")]
public class HesapApiController(UserManager<Kullanici> userManager, SignInManager<Kullanici> signInManager, TokenServisi tokenlar) : ApiTemelController
{
    /// <summary>E-posta ve şifreyle token alır. Token sonraki isteklerde "Authorization: Bearer {token}" başlığıyla gönderilir.</summary>
    [HttpPost("token")]
    [AllowAnonymous]
    [ProducesResponseType<TokenDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Token(TokenIstekDto istek)
    {
        var kullanici = await userManager.FindByEmailAsync(istek.Email);
        // Sitedeki girişle aynı kural: 5 hatalı denemede hesap kısa süre kilitlenir.
        var sonuc = kullanici is null
            ? Microsoft.AspNetCore.Identity.SignInResult.Failed
            : await signInManager.CheckPasswordSignInAsync(kullanici, istek.Sifre, lockoutOnFailure: true);

        if (sonuc.IsLockedOut)
            return Problem(detail: "Çok fazla hatalı deneme. Birkaç dakika sonra tekrar deneyin.", statusCode: StatusCodes.Status401Unauthorized, title: "Hesap kilitli");
        if (!sonuc.Succeeded)
            return Problem(detail: "E-posta veya şifre hatalı.", statusCode: StatusCodes.Status401Unauthorized, title: "Giriş başarısız");

        var roller = await userManager.GetRolesAsync(kullanici!);
        var (token, bitis) = tokenlar.Olustur(kullanici!, roller);
        return Ok(new TokenDto(token, bitis, kullanici!.TamAd, roller.ToArray()));
    }

    /// <summary>Token'ın kime ait olduğunu gösterir (token'ı denemek için).</summary>
    [HttpGet("ben")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Ben() => Ok(new
    {
        id = User.FindFirstValue(ClaimTypes.NameIdentifier),
        email = User.FindFirstValue(ClaimTypes.Email),
        roller = User.FindAll(ClaimTypes.Role).Select(c => c.Value)
    });
}
