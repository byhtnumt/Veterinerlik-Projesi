using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers.Api;

/// <summary>Üyenin tüm hayvanları için yaklaşan ve geciken aşı dozları.</summary>
[Tags("Aşı takvimi")]
[Route("api/asi-takvimi")]
public class AsiTakvimiApiController(AsiServisi asilar) : UyeApiController
{
    /// <summary>Önümüzdeki "gun" gün içindeki ve tarihi geçmiş sonraki dozlar, tarihe göre sıralı.</summary>
    /// <param name="gun">Kaç gün ileriye bakılacağı (1-365, varsayılan 60).</param>
    [HttpGet]
    [ProducesResponseType<List<AsiTakvimiDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Getir([Range(1, 365)] int gun = 60)
    {
        var takvim = await asilar.TakvimAsync(KullaniciId, gun);
        return Ok(takvim.Select(AsiTakvimiDto.Olustur));
    }
}
