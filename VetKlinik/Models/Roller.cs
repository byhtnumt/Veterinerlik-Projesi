namespace VetKlinik.Models;

// Rol adları tek yerde: [Authorize(Roles = Roller.Admin)] gibi yerlerde yazım hatası olmasın.
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";
}
