using KampusKitap.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace KampusKitap.Controllers;

/// <summary>
/// HAFTA 12 — kayıt, giriş, çıkış: kendi sayfalarımız (Hafta 12 ders notu bölüm 4).
///
/// Identity.UI paketinin HAZIR sayfaları da açık: /Identity/Account/Register, /Identity/Account/Login.
/// İkisi de aynı servisleri kullanır, aynı AspNetUsers tablosuna yazar, aynı cookie'yi verir.
/// Burada aynı işi MVC ile kendimiz yazıyoruz; hazır sayfanın içinde olan iki çağrı görünür olsun:
///
///   UserManager<IdentityUser>   kullanıcı İŞLERİ: oluştur, parolayı denetle, role ekle (veritabanı)
///   SignInManager<IdentityUser> OTURUM işleri: parolayı dene, cookie'yi ver, cookie'yi sil
///
/// İkisini de DI verir (Program.cs'teki AddDefaultIdentity). Hafta 2'nin kurucu enjeksiyonu.
///
///   GET/POST /Hesap/Kayit    yeni kullanıcı (TODO 12.2)
///   GET/POST /Hesap/Giris    e-posta + parola → cookie (TODO 12.3)
///   POST     /Hesap/Cikis    cookie'yi sil
///   GET      /Hesap/Kimim    cookie'deki claim'ler (TODO 12.6)
///   GET      /Hesap/Yasak    giriş var, yetki yok (403 yerine gösterilen sayfa)
/// </summary>
public class HesapController : Controller
{
    private readonly UserManager<IdentityUser> _kullanicilar;
    private readonly SignInManager<IdentityUser> _oturum;

    public HesapController(UserManager<IdentityUser> kullanicilar, SignInManager<IdentityUser> oturum)
    {
        _kullanicilar = kullanicilar;
        _oturum = oturum;
    }

    // ---------------------------------------------------------------
    // KAYIT
    // ---------------------------------------------------------------
    [HttpGet]
    public IActionResult Kayit() => View(new KayitVM());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitVM girdi)
    {
        if (!ModelState.IsValid)
            return View(girdi);

        // TODO 12.2 · Kullanıcıyı oluşturun, Uye rolüne ekleyin ve oturum açın
        //      ipucu: Hafta 12 ders notu bölüm 4.2 — `await _kullanicilar.CreateAsync(kullanici, girdi.Parola)`; sonuç başarısızsa `sonuc.Errors` ModelState'e; sonra `AddToRoleAsync(kullanici, "Uye")` ve `_oturum.SignInAsync(kullanici, isPersistent: false)`
        ModelState.AddModelError("", "Kayıt henüz yapılmıyor — TODO 12.2.");
        return View(girdi);
    }

    // ---------------------------------------------------------------
    // GİRİŞ
    // returnUrl: [Authorize] bir sayfaya giriş yapmadan gidildiğinde Identity buraya
    // yönlendirir ve gidilmek istenen adresi ekler: /Hesap/Giris?ReturnUrl=%2FFavori
    // ---------------------------------------------------------------
    [HttpGet]
    public IActionResult Giris(string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new GirisVM());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisVM girdi, string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(girdi);

        // TODO 12.3 · E-posta ve parolayı deneyin; doğruysa cookie verilir
        //      ipucu: Hafta 12 ders notu bölüm 4.3 — `await _oturum.PasswordSignInAsync(girdi.Eposta, girdi.Parola, girdi.BeniHatirla, lockoutOnFailure: true)`; `sonuc.Succeeded` ise returnUrl'ye (yalnızca `Url.IsLocalUrl` ise), `sonuc.IsLockedOut` ise kilit mesajı
        ModelState.AddModelError("", "Giriş henüz yapılmıyor — TODO 12.3.");
        return View(girdi);
    }

    // ---------------------------------------------------------------
    // ÇIKIŞ — POST: bir bağlantıyla (GET) çıkış yaptırılabilseydi başka bir site
    // <img src="/Hesap/Cikis"> ile kullanıcıyı habersiz çıkarabilirdi (Hafta 5, CSRF).
    // ---------------------------------------------------------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        // Set-Cookie ile cookie'nin süresi geçmişe çekilir; tarayıcı onu siler.
        await _oturum.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // ---------------------------------------------------------------
    // KİMİM — cookie'nin taşıdığı claim'ler. VERİTABANINA GİTMEZ:
    // User (ClaimsPrincipal) her request'te cookie'den kurulur (UseAuthentication).
    // ---------------------------------------------------------------
    // TODO 12.6 · Bu sayfayı yalnızca giriş yapmış kullanıcıya açın
    //      ipucu: Hafta 12 ders notu bölüm 5.1 — action'ın üstüne `[Authorize]`; giriş yapmadan açınca /Hesap/Giris?ReturnUrl=%2FHesap%2FKimim'e yönlenir
    public IActionResult Kimim()
    {
        var satirlar = User.Claims
            .Select(c => new ClaimSatiriVM(KisaAd(c.Type), c.Value))
            .ToList();
        return View(satirlar);
    }

    // "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name" → "name"
    private static string KisaAd(string tur) => tur.Contains('/') ? tur[(tur.LastIndexOf('/') + 1)..] : tur;

    // ---------------------------------------------------------------
    // YASAK — giriş yapmış ama rolü yetmeyen kullanıcı buraya yönlenir (AccessDeniedPath).
    // Giriş yapmamış kullanıcı ise Giris'e yönlenir (LoginPath). İkisi farklı sorulardır:
    //   kimsin? → Authentication      neye izinlisin? → Authorization
    // ---------------------------------------------------------------
    public IActionResult Yasak(string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }
}
