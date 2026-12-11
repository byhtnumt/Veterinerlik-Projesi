using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Servisler;
using VetKlinik.Yardimcilar;

namespace VetKlinik.Controllers.Api;

/// <summary>Giriş yapan üyenin evcil hayvanları ve aşı karneleri.</summary>
[Tags("Evcil hayvanlarım")]
[Route("api/hayvanlar")]
public class HayvanlarApiController(EvcilHayvanServisi hayvanlar, AsiServisi asilar) : UyeApiController
{
    /// <summary>Üyenin hayvanlarını listeler.</summary>
    /// <param name="tur">Yalnızca bu tür (Kedi, Kopek, Kus, Tavsan, Kemirgen, Surungen, Diger).</param>
    /// <param name="ara">Adında geçen metin.</param>
    [HttpGet]
    [ProducesResponseType<List<EvcilHayvanDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listele(HayvanTuru? tur, string? ara)
    {
        var sorgu = hayvanlar.SahibininHayvanlari(KullaniciId);
        if (tur is not null)
            sorgu = sorgu.Where(e => e.Tur == tur);
        if (!string.IsNullOrWhiteSpace(ara))
            sorgu = sorgu.Where(e => EF.Functions.ILike(e.Ad, $"%{ara.Trim()}%"));

        var liste = await sorgu.OrderBy(e => e.Ad)
            .Select(e => new EvcilHayvanDto(e.Id, e.Ad, e.Tur, e.Irk, e.DogumTarihi, e.Kilo, e.FotografYolu))
            .ToListAsync();
        return Ok(liste);
    }

    /// <summary>Tek bir hayvan. Başka üyenin hayvanı için 404 döner.</summary>
    [HttpGet("{id:int}", Name = "HayvanGetir")]
    [ProducesResponseType<EvcilHayvanDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Getir(int id)
    {
        var hayvan = await hayvanlar.BulAsync(KullaniciId, id);
        return hayvan is null ? NotFound() : Ok(EvcilHayvanDto.Olustur(hayvan));
    }

    /// <summary>Yeni hayvan ekler. 201 ve yeni kaydın adresini (Location başlığı) döner.</summary>
    [HttpPost]
    [ProducesResponseType<EvcilHayvanDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Ekle(EvcilHayvanYazDto dto)
    {
        var hayvan = await hayvanlar.EkleAsync(KullaniciId, dto.Bilgi());
        return CreatedAtRoute("HayvanGetir", new { id = hayvan.Id }, EvcilHayvanDto.Olustur(hayvan));
    }

    /// <summary>Hayvanın bilgilerini günceller.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Guncelle(int id, EvcilHayvanYazDto dto)
    {
        var hayvan = await hayvanlar.BulAsync(KullaniciId, id);
        if (hayvan is null)
            return NotFound();
        await hayvanlar.GuncelleAsync(hayvan, dto.Bilgi());
        return NoContent();
    }

    /// <summary>Hayvanı siler. Aşı kaydı veya randevu geçmişi varsa 409 döner.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await hayvanlar.SilAsync(KullaniciId, id);
        return sonuc.Basarili ? NoContent() : HataYaniti(sonuc);
    }

    /// <summary>Hayvanın aşı karnesi (en yeni aşı önce).</summary>
    [HttpGet("{id:int}/asilar")]
    [ProducesResponseType<List<AsiDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Asilar(int id)
    {
        var karne = await asilar.KarneAsync(KullaniciId, id);
        if (karne is null)
            return NotFound();
        var bugun = Bicim.Bugun;
        return Ok(karne.Select(a => AsiDto.Olustur(a, bugun)));
    }
}
