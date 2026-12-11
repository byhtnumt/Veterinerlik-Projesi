using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Giriş, kayıt ve çıkış. Identity'nin hazır sayfaları yerine kendi controller'ımız.
// UserManager: kullanıcı oluşturma, rol atama. SignInManager: oturum açma ve kapama (çerez).
public class HesapController(UserManager<Kullanici> userManager, SignInManager<Kullanici> signInManager) : Controller
{
    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(model);

        // Kullanıcı adı olarak e-postayı kullanıyoruz. 5 hatalı denemede hesap kısa süre kilitlenir.
        var sonuc = await signInManager.PasswordSignInAsync(model.Email, model.Sifre, model.BeniHatirla, lockoutOnFailure: true);

        if (sonuc.Succeeded)
            return YerelAdreseDon(returnUrl);

        if (sonuc.IsLockedOut)
            ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme yapıldı. Birkaç dakika sonra tekrar deneyin.");
        else
            // Hangisinin yanlış olduğunu söylemiyoruz: kayıtlı e-postalar tahmin edilemesin.
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");

        return View(model);
    }

    [HttpGet]
    public IActionResult Kayit() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var kullanici = new Kullanici
        {
            UserName = model.Email,
            Email = model.Email,
            Ad = model.Ad.Trim(),
            Soyad = model.Soyad.Trim(),
            PhoneNumber = model.Telefon.Replace(" ", "")
        };

        // Şifre burada özetlenir (hash); veritabanına düz şifre yazılmaz.
        var sonuc = await userManager.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            // E-posta aynı zamanda kullanıcı adı olduğu için Identity iki hata döner; aynı mesajı bir kez gösteriyoruz.
            var mesajlar = sonuc.Errors
                .Select(h => h.Code is "DuplicateUserName" or "DuplicateEmail" ? "Bu e-posta adresiyle zaten bir hesap var." : h.Description)
                .Distinct();
            foreach (var mesaj in mesajlar)
                ModelState.AddModelError(string.Empty, mesaj);
            return View(model);
        }

        // Kendi kaydolan herkes Üye'dir. Veteriner ve Admin hesaplarını yalnızca admin açar.
        await userManager.AddToRoleAsync(kullanici, Roller.Uye);
        await signInManager.SignInAsync(kullanici, isPersistent: false);

        TempData["Bilgi"] = $"Hoş geldiniz {kullanici.Ad}! Hesabınız oluşturuldu.";
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // Giriş yapmış ama yetkisi olmayan bir sayfayı açmaya çalışan kullanıcı buraya gelir (403).
    [HttpGet]
    public IActionResult ErisimEngellendi()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    // returnUrl yalnızca kendi sitemizin bir adresiyse kullanılır (açık yönlendirme saldırısına karşı).
    private IActionResult YerelAdreseDon(string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);
        return RedirectToAction("Index", "Home");
    }
}
