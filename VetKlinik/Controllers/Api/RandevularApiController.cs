using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers.Api;

/// <summary>Giriş yapan üyenin randevuları.</summary>
[Tags("Randevularım")]
[Route("api/randevular")]
public class RandevularApiController(RandevuServisi randevular) : UyeApiController
{
    /// <summary>Randevuları listeler; duruma, hayvana ve tarih aralığına göre filtrelenebilir.</summary>
    /// <param name="durum">Bekliyor, Onaylandi, Reddedildi, Tamamlandi, IptalEdildi.</param>
    /// <param name="hayvanId">Yalnızca bu hayvanın randevuları.</param>
    /// <param name="baslangic">Bu günden itibaren (dahil).</param>
    /// <param name="bitis">Bu güne kadar (dahil).</param>
    [HttpGet]
    [ProducesResponseType<List<RandevuDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listele(RandevuDurumu? durum, int? hayvanId, DateOnly? baslangic, DateOnly? bitis)
    {
        var sorgu = randevular.UyeninRandevulari(KullaniciId);
        if (durum is not null)
            sorgu = sorgu.Where(r => r.Durum == durum);
        if (hayvanId is not null)
            sorgu = sorgu.Where(r => r.EvcilHayvanId == hayvanId);
        if (baslangic is not null)
            sorgu = sorgu.Where(r => r.BaslangicZamani >= baslangic.Value.ToDateTime(TimeOnly.MinValue));
        if (bitis is not null)
            sorgu = sorgu.Where(r => r.BaslangicZamani < bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));

        var liste = await sorgu.OrderBy(r => r.BaslangicZamani).ToListAsync();
        return Ok(liste.Select(RandevuDto.Olustur));
    }

    /// <summary>Tek bir randevu. Başka üyenin randevusu için 404 döner.</summary>
    [HttpGet("{id:int}", Name = "RandevuGetir")]
    [ProducesResponseType<RandevuDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Getir(int id)
    {
        var randevu = await randevular.UyeninRandevulari(KullaniciId).FirstOrDefaultAsync(r => r.Id == id);
        return randevu is null ? NotFound() : Ok(RandevuDto.Olustur(randevu));
    }

    /// <summary>"Bekliyor" durumunda randevu oluşturur. Saat uygun değilse veya dolmuşsa 409, hayvan/hizmet yoksa 404.</summary>
    [HttpPost]
    [ProducesResponseType<RandevuDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Olustur(RandevuOlusturDto dto)
    {
        var sonuc = await randevular.OlusturAsync(KullaniciId, dto.EvcilHayvanId!.Value, dto.VeterinerId!.Value, dto.HizmetId!.Value, dto.Baslangic!.Value);
        if (!sonuc.Basarili)
            return HataYaniti(sonuc);

        // Hayvan, hekim ve hizmet adlarıyla birlikte döndürmek için yeniden okunur.
        var randevu = await randevular.UyeninRandevulari(KullaniciId).FirstAsync(r => r.Id == sonuc.Deger!.Id);
        return CreatedAtRoute("RandevuGetir", new { id = randevu.Id }, RandevuDto.Olustur(randevu));
    }

    /// <summary>Randevuyu iptal eder (bekleyen veya onaylı, en geç 24 saat önce). Kurala uymuyorsa 409.</summary>
    [HttpPost("{id:int}/iptal")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await randevular.IptalEtAsync(KullaniciId, id);
        return sonuc.Basarili ? NoContent() : HataYaniti(sonuc);
    }
}
