using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

// Yönetim panelindeki tüm controller'lar bundan türer.
// [Area] ve [Authorize] miras alındığı için her controller'a ayrı ayrı yazmaya gerek kalmaz:
// Admin rolü olmayan kimse /Admin/... altındaki hiçbir sayfayı açamaz.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public abstract class AdminController : Controller
{
}
