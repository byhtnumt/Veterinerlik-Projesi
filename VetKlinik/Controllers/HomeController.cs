using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
    // Ana sayfadaki randevu formları için, hekimi olan hizmetler.
    public async Task<IActionResult> Index()
    {
        var hizmetler = await db.Hizmetler.Where(h => h.Veterinerler.Any()).OrderBy(h => h.Ad).ToListAsync();
        return View(hizmetler);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    // Sitedeki fotoğrafların lisans ve kaynak listesi
    public IActionResult Kaynaklar()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
