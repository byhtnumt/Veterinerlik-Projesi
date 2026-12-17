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

    // ---- Profil (yalnızca Üye) ----
    // Kullanıcı her zaman oturumdan bulunur (GetUserAsync(User)); adreste ya da formda kullanıcı id'si yoktur,
    // bu yüzden kimse başkasının profilini açamaz veya değiştiremez.
    // Admin ve hekim bu sayfayı kullanmaz: admin şifresi ödev gereği sabit, hekim bilgisini admin yönetir.

    [HttpGet]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Profil()
    {
        var kullanici = await userManager.GetUserAsync(User);
        if (kullanici is null)
            return Challenge();

        return View(new ProfilViewModel
        {
            Email = kullanici.Email ?? string.Empty,
            Bilgi = new ProfilBilgiFormu { Ad = kullanici.Ad, Soyad = kullanici.Soyad, Telefon = kullanici.PhoneNumber ?? string.Empty }
        });
    }

    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    [ValidateAntiForgeryToken]
    // Prefix: formdaki alan adları "Bilgi.Ad" gibidir (sayfa modelindeki özellik adı).
    public async Task<IActionResult> Profil([Bind(Prefix = nameof(ProfilViewModel.Bilgi))] ProfilBilgiFormu form)
    {
        var kullanici = await userManager.GetUserAsync(User);
        if (kullanici is null)
            return Challenge();

        if (!ModelState.IsValid)
            return View(new ProfilViewModel { Email = kullanici.Email ?? string.Empty, Bilgi = form });

        kullanici.Ad = form.Ad.Trim();
        kullanici.Soyad = form.Soyad.Trim();
        kullanici.PhoneNumber = form.Telefon.Replace(" ", "");   // kayıttaki gibi boşluksuz saklanır
        var sonuc = await userManager.UpdateAsync(kullanici);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            return View(new ProfilViewModel { Email = kullanici.Email ?? string.Empty, Bilgi = form });
        }

        TempData["Bilgi"] = "Profil bilgileriniz güncellendi.";
        return RedirectToAction(nameof(Profil));
    }

    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SifreDegistir([Bind(Prefix = nameof(ProfilViewModel.Sifre))] SifreDegistirFormu form)
    {
        var kullanici = await userManager.GetUserAsync(User);
        if (kullanici is null)
            return Challenge();

        // Hata olursa sayfa yeniden gösterilir; üstteki bilgi formu veritabanındaki değerlerle doldurulur.
        ProfilViewModel Sayfa() => new()
        {
            Email = kullanici.Email ?? string.Empty,
            Bilgi = new ProfilBilgiFormu { Ad = kullanici.Ad, Soyad = kullanici.Soyad, Telefon = kullanici.PhoneNumber ?? string.Empty }
        };

        if (!ModelState.IsValid)
            return View(nameof(Profil), Sayfa());

        // Identity mevcut şifreyi doğrular, yeni şifreyi özetler (hash) ve güvenlik damgasını yeniler.
        var sonuc = await userManager.ChangePasswordAsync(kullanici, form.MevcutSifre, form.YeniSifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(
                    hata.Code == "PasswordMismatch" ? $"{nameof(ProfilViewModel.Sifre)}.{nameof(SifreDegistirFormu.MevcutSifre)}" : string.Empty,
                    hata.Code == "PasswordMismatch" ? "Mevcut şifre hatalı." : hata.Description);
            return View(nameof(Profil), Sayfa());
        }

        // Güvenlik damgası değiştiği için çerez yenilenir; yoksa kullanıcı bir süre sonra oturumdan atılırdı.
        await signInManager.RefreshSignInAsync(kullanici);
        TempData["Bilgi"] = "Şifreniz değiştirildi.";
        return RedirectToAction(nameof(Profil));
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
