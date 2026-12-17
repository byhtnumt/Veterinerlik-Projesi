using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Servisler;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

public class HomeController(ApplicationDbContext db, VeterinerServisi veterinerler) : Controller
{
    public async Task<IActionResult> Index()
    {
        return View(new AnaSayfaViewModel
        {
            // Randevu formları için yalnızca hekimi olan hizmetler.
            Hizmetler = await db.Hizmetler.Where(h => h.Veterinerler.Any()).OrderBy(h => h.Ad).ToListAsync(),
            // Hekim kartları: REST API ve MCP'nin kullandığı aynı sorgu (uzmanlık ve hizmetleriyle birlikte).
            Hekimler = await veterinerler.Ara().OrderBy(v => v.Ad).ThenBy(v => v.Soyad).ToListAsync()
        });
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
