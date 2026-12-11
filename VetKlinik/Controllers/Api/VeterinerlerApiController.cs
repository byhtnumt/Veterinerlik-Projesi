using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Dtos;
using VetKlinik.Servisler;
using VetKlinik.Yardimcilar;

namespace VetKlinik.Controllers.Api;

/// <summary>Hekimler ve boş randevu saatleri (herkese açık).</summary>
[Tags("Hekimler ve boş saatler")]
[Route("api/veterinerler")]
public class VeterinerlerApiController(VeterinerServisi veterinerler, RandevuServisi randevular) : ApiTemelController
{
    /// <summary>Hekimleri listeler.</summary>
    /// <param name="hizmetId">Yalnızca bu hizmeti veren hekimler.</param>
    /// <param name="uzmanlik">Uzmanlık adında geçen metin (örnek: cerrahi).</param>
    /// <param name="ara">Ad veya soyadında geçen metin.</param>
    [HttpGet]
    [ProducesResponseType<List<VeterinerDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listele(int? hizmetId, string? uzmanlik, string? ara)
    {
        var liste = await veterinerler.Ara(hizmetId, uzmanlik, ara).ToListAsync();
        return Ok(liste.Select(VeterinerDto.Olustur));
    }

    /// <summary>Tek bir hekim (uzmanlıklar, verdiği hizmetler, haftalık plan).</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<VeterinerDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Getir(int id)
    {
        var hekim = await veterinerler.Ara().FirstOrDefaultAsync(v => v.Id == id);
        return hekim is null ? NotFound() : Ok(VeterinerDto.Olustur(hekim));
    }

    /// <summary>Hekimin seçilen gün ve hizmet için boş başlangıç saatleri (15 dakikada bir, hizmet süresi ve çakışmalar hesaba katılır).</summary>
    /// <param name="id">Hekim.</param>
    /// <param name="hizmetId">Hizmet (süresi için).</param>
    /// <param name="gun">Gün, örnek: 2026-12-07. Bugünden en fazla 30 gün sonrası.</param>
    [HttpGet("{id:int}/uygun-saatler")]
    [ProducesResponseType<UygunSaatlerDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UygunSaatler(int id, [FromQuery] int hizmetId, [FromQuery] DateOnly gun)
    {
        var sonuc = await randevular.UygunSaatleriSorgulaAsync(id, hizmetId, gun);
        if (!sonuc.Basarili)
            return HataYaniti(sonuc);
        return Ok(new UygunSaatlerDto(id, hizmetId, gun, sonuc.Deger!.SureDakika, sonuc.Deger.Saatler.Select(Bicim.Saat).ToArray()));
    }
}
