using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

// Uygulama açılırken bir kez çalışır: bekleyen migration'ları uygular, rolleri ve admin hesabını oluşturur.
// Zaten varsa hiçbir şey yapmaz, yani her açılışta güvenle çalışabilir.
public static class BaslangicVerisi
{
    public static async Task OlusturAsync(IServiceProvider servisler)
    {
        using var scope = servisler.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Kullanici>>();
        var ayarlar = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        // Veritabanı yoksa oluşturur, eksik migration varsa uygular.
        await db.Database.MigrateAsync();

        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        // Admin bilgileri appsettings.json'daki "Admin" bölümünden okunur.
        var email = ayarlar["Admin:Email"] ?? throw new InvalidOperationException("Admin:Email ayarı eksik.");
        var sifre = ayarlar["Admin:Sifre"] ?? throw new InvalidOperationException("Admin:Sifre ayarı eksik.");

        if (await userManager.FindByEmailAsync(email) is null)
        {
            var admin = new Kullanici { UserName = email, Email = email, EmailConfirmed = true, Ad = "Klinik", Soyad = "Yöneticisi" };
            var sonuc = await userManager.CreateAsync(admin, sifre);
            if (!sonuc.Succeeded)
                throw new InvalidOperationException("Admin oluşturulamadı: " + string.Join(", ", sonuc.Errors.Select(e => e.Description)));
            await userManager.AddToRoleAsync(admin, Roller.Admin);
        }
    }
}
