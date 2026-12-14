using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Admin.Controllers;

public class PanelController(ApplicationDbContext db, UserManager<Kullanici> userManager) : AdminController
{
    public async Task<IActionResult> Index()
    {
        var ozet = new PanelOzetViewModel(
            HizmetSayisi: await db.Hizmetler.CountAsync(),
            UzmanlikSayisi: await db.Uzmanliklar.CountAsync(),
            VeterinerSayisi: await db.Veterinerler.CountAsync(),
            UyeSayisi: (await userManager.GetUsersInRoleAsync(Roller.Uye)).Count,
            BekleyenRandevuSayisi: await db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor));
        return View(ozet);
    }
}
