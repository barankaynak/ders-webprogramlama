using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KampusKitap.Data;
using KampusKitap.Dtos;
using KampusKitap.Models;

namespace KampusKitap.Controllers.Api;

/// <summary>
/// HAFTA 13 — Web API: aynı kitaplar, HTML yerine JSON (Hafta 13 ders notu bölüm 2).
///
/// KitapController ile farkları:
///   · Controller değil ControllerBase: View() yok, çünkü response bir sayfa değil VERİ.
///   · [ApiController]: geçersiz model otomatik 400, gövdeden okuma ([FromBody]) varsayılan.
///   · [Route("api/[controller]")]: adresi attribute verir → /api/kitaplar.
///     Conventional route (/{controller}/{action}) bu controller'a hiç uğramaz.
///
/// Kaynak odaklı adresler (bölüm 1.3): fiil adreste değil, HTTP METODUNDA.
///   GET    /api/kitaplar          → liste          200
///   GET    /api/kitaplar/5        → tek kitap      200 · 404
///   POST   /api/kitaplar          → ekle           201 + Location · 400 · 401
///   PUT    /api/kitaplar/5        → tümüyle güncelle 204 · 400 · 404
///   DELETE /api/kitaplar/5        → sil            204 · 404
/// </summary>
// ✔ TODO 13.1 · Controller'ı bir API controller'ı yapın: `[ApiController]`
[ApiController]
[Route("api/[controller]")]
public class KitaplarController : ControllerBase
{
    private readonly KampusKitapContext _db;

    public KitaplarController(KampusKitapContext db)
    {
        _db = db;
    }

    // GET /api/kitaplar            GET /api/kitaplar?kategori=2
    // ActionResult<T>: ya bir T (200 + JSON) ya da bir durum (NotFound(), BadRequest() …).
    [HttpGet]
    public async Task<ActionResult<IEnumerable<KitapDto>>> Liste(int? kategori)
    {
        var sorgu = _db.Kitaplar.AsQueryable();
        if (kategori is not null)
            sorgu = sorgu.Where(k => k.KategoriId == kategori);

        // ✔ TODO 13.3 · Entity yerine DTO döndürün: `Select(k => new KitapDto(…))`
        var kitaplar = await sorgu
            .OrderBy(k => k.Id)
            .Select(k => new KitapDto(k.Id, k.Baslik, k.Yazar, k.Fiyat, k.Kategori!.Ad))
            .ToListAsync();
        return kitaplar;
    }

    // GET /api/kitaplar/5
    // {id:int} — Hafta 3'teki route kısıtı: /api/kitaplar/abc bu action'a eşleşmez (404).
    [HttpGet("{id:int}")]
    public async Task<ActionResult<KitapDto>> Getir(int id)
    {
        var kitap = await _db.Kitaplar
            .Where(k => k.Id == id)
            .Select(k => new KitapDto(k.Id, k.Baslik, k.Yazar, k.Fiyat, k.Kategori!.Ad))
            .FirstOrDefaultAsync();

        // ✔ TODO 13.2 · Kitap yoksa 404 döndürün: `if (kitap is null) return NotFound();`
        if (kitap is null)
            return NotFound();
        return kitap;
    }

    // POST /api/kitaplar      gövde: {"baslik":"…","yazar":"…","fiyat":120,"kategoriId":1}
    // Yazma işleri yalnızca Admin'e açık. API'de kimlik çoğunlukla cookie ile değil TOKEN ile
    // gelir (ders notu bölüm 4): istemci /api/hesap/login'den token alır, her request'te
    // Authorization: Bearer … başlığıyla gönderir.
    // ✔ TODO 13.6 · Yazma işlerini token'lı Admin'e açın (POST, PUT, DELETE)
    [Authorize(AuthenticationSchemes = "Identity.Bearer", Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<KitapDto>> Ekle(KitapYazDto girdi)
    {
        if (!await _db.Kategoriler.AnyAsync(k => k.Id == girdi.KategoriId))
        {
            ModelState.AddModelError(nameof(girdi.KategoriId), "Böyle bir kategori yok.");
            return ValidationProblem(ModelState);   // otomatik 400 ile aynı biçim (ProblemDetails)
        }

        var kitap = new Kitap
        {
            Baslik = girdi.Baslik,
            Yazar = girdi.Yazar,
            Fiyat = girdi.Fiyat,
            KategoriId = girdi.KategoriId
        };
        _db.Kitaplar.Add(kitap);
        await _db.SaveChangesAsync();

        var dto = await _db.Kitaplar
            .Where(k => k.Id == kitap.Id)
            .Select(k => new KitapDto(k.Id, k.Baslik, k.Yazar, k.Fiyat, k.Kategori!.Ad))
            .FirstAsync();

        // ✔ TODO 13.4 · Oluşturulan kaynağı 201 ve adresiyle döndürün: `CreatedAtAction`
        return CreatedAtAction(nameof(Getir), new { id = dto.Id }, dto);
    }

    // PUT /api/kitaplar/5 — kitabın TAMAMINI yeniden yazar (gönderilmeyen alan varsayılana döner).
    // ✔ TODO 13.6 · Yazma işlerini token'lı Admin'e açın (POST, PUT, DELETE)
    [Authorize(AuthenticationSchemes = "Identity.Bearer", Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Guncelle(int id, KitapYazDto girdi)
    {
        var kitap = await _db.Kitaplar.FindAsync(id);
        if (kitap is null)
            return NotFound();
        if (!await _db.Kategoriler.AnyAsync(k => k.Id == girdi.KategoriId))
        {
            ModelState.AddModelError(nameof(girdi.KategoriId), "Böyle bir kategori yok.");
            return ValidationProblem(ModelState);   // otomatik 400 ile aynı biçim (ProblemDetails)
        }

        kitap.Baslik = girdi.Baslik;
        kitap.Yazar = girdi.Yazar;
        kitap.Fiyat = girdi.Fiyat;
        kitap.KategoriId = girdi.KategoriId;
        await _db.SaveChangesAsync();
        return NoContent();          // 204: oldu, söylenecek bir şey yok
    }

    // DELETE /api/kitaplar/5
    // ✔ TODO 13.6 · Yazma işlerini token'lı Admin'e açın (POST, PUT, DELETE)
    [Authorize(AuthenticationSchemes = "Identity.Bearer", Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Sil(int id)
    {
        var kitap = await _db.Kitaplar.FindAsync(id);
        if (kitap is null)
            return NotFound();
        _db.Kitaplar.Remove(kitap);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
