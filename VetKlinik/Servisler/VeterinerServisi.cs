using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Servisler;

// Herkese açık hekim ve hizmet listeleri.
public class VeterinerServisi(ApplicationDbContext db)
{
    public Task<List<Hizmet>> HizmetlerAsync() => db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();

    // LINQ ile adım adım filtre: yalnızca verilen ölçütler sorguya eklenir.
    public IQueryable<Veteriner> Ara(int? hizmetId = null, string? uzmanlik = null, string? ara = null)
    {
        IQueryable<Veteriner> sorgu = db.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.CalismaSaatleri);

        if (hizmetId is not null)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));
        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => EF.Functions.ILike(u.Ad, $"%{uzmanlik.Trim()}%")));
        if (!string.IsNullOrWhiteSpace(ara))
            sorgu = sorgu.Where(v => EF.Functions.ILike(v.Ad + " " + v.Soyad, $"%{ara.Trim()}%"));

        return sorgu.OrderBy(v => v.Ad).ThenBy(v => v.Soyad);
    }
}
