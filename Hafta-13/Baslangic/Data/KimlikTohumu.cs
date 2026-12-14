using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KampusKitap.Data;

/// <summary>
/// HAFTA 12 — rolleri ve iki deneme kullanıcısını oluşturur (Hafta 12 ders notu bölüm 5.2).
///
/// Neden HasData değil? Kullanıcının parolası özetlenerek (hash) yazılır ve özet her seferinde
/// farklı çıkar (tuz). Bunu UserManager yapar; migration'a sabit bir satır olarak yazamayız.
/// Bu yüzden uygulama açılırken, servislerle oluşturuyoruz. Zaten varsa dokunmaz.
///
/// ⚠️ Parola appsettings.Development.json'dan gelir ve YALNIZCA DERS İÇİNDİR. Gerçek bir
///    uygulamada yönetici parolası kaynak koda ve depoya yazılmaz.
/// </summary>
public static class KimlikTohumu
{
    public static readonly string[] Roller = ["Admin", "Uye"];

    public static async Task TohumlaAsync(IServiceProvider servisler, IConfiguration ayarlar)
    {
        using var kapsam = servisler.CreateScope();
        var db = kapsam.ServiceProvider.GetRequiredService<KampusKitapContext>();

        // Migration uygulanmadan AspNetRoles tablosu yoktur; sorgu "no such table" ile düşerdi.
        // Önce Add-Migration + Update-Database (Hafta 12 uygulama, A).
        if ((await db.Database.GetPendingMigrationsAsync()).Any())
        {
            Console.WriteLine("⚠ Uygulanmamış migration var: roller ve deneme kullanıcıları oluşturulmadı. Update-Database çalıştırın.");
            return;
        }

        var roller = kapsam.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var rol in Roller)
            if (!await roller.RoleExistsAsync(rol))
                await roller.CreateAsync(new IdentityRole(rol));

        var parola = ayarlar["Tohum:Parola"];
        if (string.IsNullOrEmpty(parola))
            return;   // Development dışında deneme kullanıcısı yok

        var kullanicilar = kapsam.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        await KullaniciAsync(kullanicilar, "admin@kampus.test", parola, "Admin");
        await KullaniciAsync(kullanicilar, "uye@kampus.test", parola, "Uye");
    }

    private static async Task KullaniciAsync(UserManager<IdentityUser> kullanicilar, string eposta, string parola, string rol)
    {
        if (await kullanicilar.FindByEmailAsync(eposta) is not null)
            return;
        var k = new IdentityUser { UserName = eposta, Email = eposta, EmailConfirmed = true };
        var sonuc = await kullanicilar.CreateAsync(k, parola);
        if (!sonuc.Succeeded)
        {
            Console.WriteLine($"⚠ {eposta} oluşturulamadı: {string.Join(" ", sonuc.Errors.Select(e => e.Description))}");
            return;
        }
        await kullanicilar.AddToRoleAsync(k, rol);
    }
}
