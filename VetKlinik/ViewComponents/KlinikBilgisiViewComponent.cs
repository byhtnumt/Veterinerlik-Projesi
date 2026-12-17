using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;

namespace VetKlinik.ViewComponents;

// Sitenin alt bölümündeki klinik bilgisi (ad, adres, telefon, açık saatler).
// ViewComponent kendi verisini kendisi okur; böylece her controller'ın bu bilgiyi ViewData'ya koyması gerekmez.
// Görünümü: Views/Shared/Components/KlinikBilgisi/Default.cshtml
public class KlinikBilgisiViewComponent(ApplicationDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync() =>
        View(await db.Klinikler.AsNoTracking().FirstOrDefaultAsync());
}
