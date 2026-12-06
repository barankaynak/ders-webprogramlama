using System.Security.Claims;
using KampusKitap.Data;
using KampusKitap.Models;
using KampusKitap.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KampusKitap.Controllers;

/// <summary>
/// HAFTA 12 — kullanıcıya ait veri: Favorilerim (Hafta 12 ders notu bölüm 5.3).
///
/// [Authorize] SINIFIN üstünde: bütün action'lar giriş ister. Ama giriş yapmış olmak
/// "her satıra izinlisin" demek değildir. Her sorgu, satırın SAHİBİNE göre süzülür:
/// kullanıcı Id'si cookie'deki NameIdentifier claim'inden okunur, formdan ya da URL'den değil.
///
///   GET  /Favori           yalnızca BENİM favorilerim (TODO 12.7)
///   POST /Favori/Ekle/5    kitabı favorilerime ekle
///   POST /Favori/Sil/3     favori satırını sil: yalnızca benimse (TODO 12.8)
/// </summary>
[Authorize]
public class FavoriController : Controller
{
    private readonly KampusKitapContext _db;

    public FavoriController(KampusKitapContext db)
    {
        _db = db;
    }

    // Giriş yapmış kullanıcının Id'si. Cookie'de, NameIdentifier claim'i olarak durur;
    // veritabanına gitmeden okunur. [Authorize] sayesinde burada her zaman doludur.
    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // GET /Favori
    public async Task<IActionResult> Index()
    {
        // TODO 12.7 · Listeyi yalnızca giriş yapan kullanıcının favorileriyle sınırlayın
        //      ipucu: Hafta 12 ders notu bölüm 5.3 — sorguya `.Where(f => f.KullaniciId == KullaniciId)` ekleyin. Boşken iki kullanıcıyla deneyin: herkes herkesin listesini görür
        var sorgu = _db.Favoriler.AsQueryable();

        // Hafta 11: Select ile yalnızca gereken sütunlar; Kitap ve Kullanici için JOIN'ler kurulur.
        var liste = await sorgu
            .OrderByDescending(f => f.Eklendi)
            .Select(f => new FavoriSatiriVM
            {
                Id = f.Id,
                KitapId = f.KitapId,
                Baslik = f.Kitap!.Baslik,
                Sahibi = f.Kullanici!.Email ?? "",
                Eklendi = f.Eklendi
            })
            .ToListAsync();
        return View(liste);
    }

    // POST /Favori/Ekle/5 — Kitap/Detay'daki "☆ Favorilere ekle" düğmesi
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(int id)
    {
        if (!await _db.Kitaplar.AnyAsync(k => k.Id == id))
            return NotFound();

        // Aynı kitap ikinci kez eklenmez.
        var varMi = await _db.Favoriler.AnyAsync(f => f.KullaniciId == KullaniciId && f.KitapId == id);
        if (!varMi)
        {
            _db.Favoriler.Add(new Favori { KullaniciId = KullaniciId, KitapId = id, Eklendi = DateTime.Now });
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    // POST /Favori/Sil/3
    // 🕳️ IDOR (Insecure Direct Object Reference): id URL'de, herkes değiştirebilir.
    // Satırı yalnızca Id ile bulursak, giriş yapmış HERHANGİ bir kullanıcı başkasının
    // favorisini silebilir. [Authorize] bunu engellemez: o yalnızca "giriş var mı" diye sorar.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        // TODO 12.8 · Satırı sahibine göre bulun: başkasının favorisi silinemesin
        //      ipucu: Hafta 12 ders notu bölüm 5.4 — `FirstOrDefaultAsync(f => f.Id == id && f.KullaniciId == KullaniciId)`; bulunamazsa `NotFound()`
        var favori = await _db.Favoriler.FindAsync(id);

        // Başkasının satırı da "yok" sayılır: 404. (403 demek, o Id'nin var olduğunu söylerdi.)
        if (favori is null)
            return NotFound();

        _db.Favoriler.Remove(favori);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
