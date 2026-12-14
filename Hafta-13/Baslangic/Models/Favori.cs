using Microsoft.AspNetCore.Identity;

namespace KampusKitap.Models;

/// <summary>
/// HAFTA 12 — kullanıcıya ait veri (Hafta 12 ders notu bölüm 5.3).
///
/// Bir satır = "bu kullanıcı bu kitabı favorilere ekledi". İki bire-çok ilişki (Hafta 11):
///   IdentityUser 1 ── N Favori      (KullaniciId → AspNetUsers.Id)
///   Kitap        1 ── N Favori      (KitapId     → Kitaplar.Id)
///
/// KullaniciId'yi formdan ALMAYIZ. Giriş yapmış kullanıcının kimliği cookie'deki
/// claim'den okunur (NameIdentifier); formdan gelseydi kullanıcı başkasının adına ekleyebilirdi.
/// </summary>
public class Favori
{
    public int Id { get; set; }

    // Identity'nin kullanıcı anahtarı string'dir (bir GUID metni): "3f2c…-…".
    public string KullaniciId { get; set; } = "";
    public IdentityUser? Kullanici { get; set; }

    public int KitapId { get; set; }
    public Kitap? Kitap { get; set; }

    public DateTime Eklendi { get; set; }
}
