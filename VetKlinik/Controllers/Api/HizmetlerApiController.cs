using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api;

/// <summary>Klinikte verilen hizmetler (herkese açık).</summary>
[Tags("Hizmetler")]
[Route("api/hizmetler")]
public class HizmetlerApiController(ApplicationDbContext db) : ApiTemelController
{
    /// <summary>Hizmetleri listeler; ada, ücrete ve süreye göre filtrelenip sıralanabilir.</summary>
    /// <param name="ara">Adında veya açıklamasında geçen metin.</param>
    /// <param name="enFazlaUcret">Bu ücret ve altı (TL).</param>
    /// <param name="enFazlaSure">Bu süre ve altı (dakika).</param>
    /// <param name="siralama">ad (varsayılan), ucret veya sure.</param>
    /// <param name="azalan">true ise büyükten küçüğe.</param>
    [HttpGet]
    [ProducesResponseType<List<HizmetDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listele(string? ara, decimal? enFazlaUcret, int? enFazlaSure, string siralama = "ad", bool azalan = false)
    {
        IQueryable<Hizmet> sorgu = db.Hizmetler;
        if (!string.IsNullOrWhiteSpace(ara))
            sorgu = sorgu.Where(h => EF.Functions.ILike(h.Ad, $"%{ara.Trim()}%") || EF.Functions.ILike(h.Aciklama ?? "", $"%{ara.Trim()}%"));
        if (enFazlaUcret is not null)
            sorgu = sorgu.Where(h => h.Ucret <= enFazlaUcret);
        if (enFazlaSure is not null)
            sorgu = sorgu.Where(h => h.SureDakika <= enFazlaSure);

        sorgu = (siralama.ToLowerInvariant(), azalan) switch
        {
            ("ucret", false) => sorgu.OrderBy(h => h.Ucret),
            ("ucret", true) => sorgu.OrderByDescending(h => h.Ucret),
            ("sure", false) => sorgu.OrderBy(h => h.SureDakika),
            ("sure", true) => sorgu.OrderByDescending(h => h.SureDakika),
            (_, true) => sorgu.OrderByDescending(h => h.Ad),
            _ => sorgu.OrderBy(h => h.Ad)
        };

        // Select ile yalnızca DTO'nun alanları veritabanından çekilir.
        var liste = await sorgu.Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret)).ToListAsync();
        return Ok(liste);
    }

    /// <summary>Tek bir hizmet.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<HizmetDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Getir(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        return hizmet is null ? NotFound() : Ok(HizmetDto.Olustur(hizmet));
    }
}
