using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

// IdentityDbContext<Kullanici>: kullanıcı ve rol tablolarını (AspNetUsers, AspNetRoles...) hazır getirir.
// Bizim tablolarımızı DbSet olarak üstüne ekliyoruz.
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<Kullanici>(options)
{
    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<CalismaSaati> CalismaSaatleri => Set<CalismaSaati>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity tablolarının ayarları için önce temel sınıfın metodu çağrılmalı.
        base.OnModelCreating(builder);

        // Çoktan çoğa ilişkiler: EF Core ara tabloyu kendisi oluşturur. Tablo adlarını biz veriyoruz.
        builder.Entity<Veteriner>()
            .HasMany(v => v.Uzmanliklar)
            .WithMany(u => u.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerUzmanliklari"));

        builder.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler)
            .WithMany(h => h.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));

        // Bir hesap en fazla bir hekime bağlanabilir.
        builder.Entity<Veteriner>()
            .HasIndex(v => v.KullaniciId)
            .IsUnique();

        // Hesap silinirse hekim kaydı kalır, sadece bağlantısı boşalır.
        builder.Entity<Veteriner>()
            .HasOne(v => v.Kullanici)
            .WithMany()
            .HasForeignKey(v => v.KullaniciId)
            .OnDelete(DeleteBehavior.SetNull);

        // Hekim silinirse çalışma planı da silinir.
        builder.Entity<CalismaSaati>()
            .HasOne(c => c.Veteriner)
            .WithMany(v => v.CalismaSaatleri)
            .HasForeignKey(c => c.VeterinerId)
            .OnDelete(DeleteBehavior.Cascade);

        // Tür enum'u veritabanında sayı yerine okunur metin olarak ("Kedi") tutulur.
        builder.Entity<EvcilHayvan>()
            .Property(e => e.Tur)
            .HasConversion<string>()
            .HasMaxLength(30);

        // Üye silinirse hayvanları da silinir.
        builder.Entity<EvcilHayvan>()
            .HasOne(e => e.Sahip)
            .WithMany()
            .HasForeignKey(e => e.SahipId)
            .OnDelete(DeleteBehavior.Cascade);

        // Hayvan silinirse aşı kayıtları ve randevuları da silinir.
        builder.Entity<AsiKaydi>()
            .HasOne(a => a.EvcilHayvan)
            .WithMany(e => e.AsiKayitlari)
            .HasForeignKey(a => a.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan)
            .WithMany(e => e.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        // Randevusu olan hekim veya hizmet silinemez (Restrict): geçmiş kayıtlar bozulmasın.
        builder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany()
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        // Çakışma sorgusu "bu hekimin bu aralıktaki randevuları" diye arar; bu index sorguyu hızlandırır.
        builder.Entity<Randevu>()
            .HasIndex(r => new { r.VeterinerId, r.BaslangicZamani });

        // Başlangıç verisi: uygulama ilk açıldığında boş olmasın diye. Admin panelinden değiştirilebilir.
        builder.Entity<Klinik>().HasData(new Klinik
        {
            Id = 1,
            Ad = "Venpati Veteriner Kliniği",
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(19, 0)
        });

        builder.Entity<Uzmanlik>().HasData(
            new Uzmanlik { Id = 1, Ad = "Küçük hayvan" },
            new Uzmanlik { Id = 2, Ad = "Egzotik hayvan" },
            new Uzmanlik { Id = 3, Ad = "Cerrahi" },
            new Uzmanlik { Id = 4, Ad = "Dermatoloji" });

        // Ücretler örnek değerlerdir; admin panelinden güncellenir.
        builder.Entity<Hizmet>().HasData(
            new Hizmet { Id = 1, Ad = "Muayene", Aciklama = "Genel kontrol, kilo ölçümü ve hekim notu", SureDakika = 30, Ucret = 750 },
            new Hizmet { Id = 2, Ad = "Aşı", Aciklama = "Aşı karnesine işlenir, sonraki doz tarihiyle", SureDakika = 20, Ucret = 600 },
            new Hizmet { Id = 3, Ad = "Kısırlaştırma", Aciklama = "Cerrahi uzmanlığı olan hekimle", SureDakika = 120, Ucret = 4500 },
            new Hizmet { Id = 4, Ad = "Diş temizliği", Aciklama = "Diş taşı temizliği ve ağız kontrolü", SureDakika = 60, Ucret = 2000 },
            new Hizmet { Id = 5, Ad = "Tıraş ve bakım", Aciklama = "Tüy kesimi, tırnak ve kulak bakımı", SureDakika = 45, Ucret = 900 });
    }
}
