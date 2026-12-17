using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers.Api;

/// <summary>Yönetici raporları. Yalnızca Admin rolündeki kullanıcının JWT'siyle çağrılır.</summary>
[Tags("Raporlar (Admin)")]
[Route("api/raporlar")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = Roller.Admin)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class RaporlarApiController(RaporServisi raporlar) : ApiTemelController
{
    /// <summary>Hizmet türüne göre randevu sayısı ve ciro. Ciro yalnızca tamamlanan randevulardan hesaplanır.</summary>
    /// <param name="baslangic">İsteğe bağlı, bu günden itibaren (örnek: 2026-12-01).</param>
    /// <param name="bitis">İsteğe bağlı, bu gün dahil (örnek: 2026-12-31).</param>
    [HttpGet("hizmetler")]
    [ProducesResponseType<HizmetRaporuDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Hizmetler([FromQuery] DateOnly? baslangic, [FromQuery] DateOnly? bitis)
    {
        var sonuc = await raporlar.HizmetRaporuAsync(baslangic, bitis);
        if (!sonuc.Basarili)
            return HataYaniti(sonuc);

        var satirlar = sonuc.Deger!.Select(HizmetRaporSatiriDto.Olustur).ToList();
        return Ok(new HizmetRaporuDto(
            baslangic, bitis,
            satirlar.Sum(s => s.ToplamRandevu),
            satirlar.Sum(s => s.Ciro),
            satirlar));
    }
}
