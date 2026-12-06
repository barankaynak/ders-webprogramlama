using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using KampusKitap.Data;
using KampusKitap.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------
// 2. EVRE — servis kaydı
// Bu satırlar builder.Build()'dan ÖNCE olmak ZORUNDA.
// Sonrasına yazarsanız proje derlenir ama uygulama AÇILIRKEN düşer (Hafta 7'de ölçüldü):
//   InvalidOperationException: The service collection cannot be modified because it is read-only.
// ---------------------------------------------------------------
builder.Services.AddControllersWithViews();

// Yaşam döngüsünü değiştirip farkı gözleyin (ders notu bölüm 5.3):
//   AddSingleton → sayaç artarak gider   (1, 2, 3, ...)
//   AddScoped    → her request'te 1'den başlar
//   AddTransient → her enjeksiyonda yeni nesne
builder.Services.AddSingleton<IZiyaretSayaci, ZiyaretSayaci>();

// HAFTA 7 — Session (Hafta 7 ders notu bölüm 3.2).
// Session verisi SUNUCUDA durur; tarayıcıda yalnızca anahtarı taşıyan bir cookie olur.
// Verinin durduğu yer: sunucunun belleği. Bu projede satır olmadan da çalışıyor (MVC bellek
// içi önbelleği zaten kaydediyor — ölçüldü); yine de yazıyoruz: Redis'e ya da SQL Server'a
// geçerken değişecek satır budur.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromMinutes(20);   // 20 dk request gelmezse silinir (varsayılan)
});

// HAFTA 10 — DbContext'i DI'ya kaydediyoruz (Hafta 10 ders notu bölüm 4.4).
// Hafta 2'deki servis kaydının aynısı: controller kurucusunda KampusKitapContext
// istediğinde nesneyi DI üretir. AddDbContext onu Scoped kaydeder: her request'e bir context.
// UseSqlite → provider; bağlantı dizesi appsettings.json → ConnectionStrings:KampusKitap.
// Satır yoksa /Kitap açılırken: "Unable to resolve service for type 'KampusKitap.Data.KampusKitapContext'".
builder.Services.AddDbContext<KampusKitapContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("KampusKitap")));

// HAFTA 12 — ASP.NET Core Identity (Hafta 12 ders notu bölüm 3.3).
// AddDefaultIdentity tek satırda üç şey kaydeder:
//   · Authentication: cookie şeması (.AspNetCore.Identity.Application)
//   · UserManager / SignInManager: kullanıcı ve oturum işleri (HesapController bunları ister)
//   · Identity.UI'nin hazır sayfaları (/Identity/Account/Login …) — MapRazorPages ile açılır
// AddRoles: rol desteği AYRICA istenir (Hafta 12 Hata Köşesi, ölçüldü). Satır yoksa
//   · KimlikTohumu açılışta düşer: No service for type 'RoleManager`1[IdentityRole]' has been registered.
//   · tohum olmasa bile cookie'ye role claim'i yazılmaz: Admin bile /Hesap/Yasak'a düşer.
// AddEntityFrameworkStores: kullanıcılar ve roller BİZİM context'imizde saklanır.
builder.Services.AddDefaultIdentity<IdentityUser>(o =>
    {
        // Parola politikası (Hafta 12 ders notu bölüm 3.4). Varsayılan: en az 6 karakter,
        // büyük harf, küçük harf, rakam ve harf-rakam dışı bir karakter.
        o.Password.RequiredLength = 8;
        o.Password.RequireNonAlphanumeric = false;

        // Kayıtta e-posta onayı istemiyoruz (onay e-postası gönderecek servisimiz yok).
        o.SignIn.RequireConfirmedAccount = false;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<KampusKitapContext>();

// Cookie'nin yönlendirdiği adresler: hazır sayfalar yerine kendi HesapController'ımız.
//   LoginPath        → giriş yapmamış kullanıcı [Authorize] bir sayfaya gelince (302)
//   AccessDeniedPath → giriş yapmış ama rolü yetmeyen kullanıcı gelince (302)
builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Hesap/Giris";
    o.AccessDeniedPath = "/Hesap/Yasak";
});

var app = builder.Build();

// HAFTA 12 — Admin ve Uye rolleri + iki deneme kullanıcısı (Data/KimlikTohumu.cs).
// Migration uygulanmamışsa yalnızca uyarı yazar, uygulama yine açılır.
await KimlikTohumu.TohumlaAsync(app.Services, app.Configuration);

// HAFTA 6 — kültürü sabitliyoruz (Hafta 6 ders notu bölüm 4.4).
// Sunucu "120,50"yi her makinede aynı okusun: virgül ondalık, nokta binlik.
// Sabitlemezsek kültür işletim sisteminden gelir; en-US bir makinede aynı
// form başka sayı bağlar. İstemci tarafında wwwroot/js/dogrulama-tr.js aynı
// biçimi konuşuyor — ikisi birlikte değişir.
var trTR = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(trTR),
    SupportedCultures = [trTR],
    SupportedUICultures = [trTR]
});

// ---------------------------------------------------------------
// 4. EVRE — Middleware Pipeline
// SIRA ÖNEMLİDİR. Bozmak çoğu zaman hata vermez; sessizce yanlış çalışır.
// ---------------------------------------------------------------

// Günlükleyen middleware (ders notu bölüm 4.4).
// next() çağrısını yorum satırı yapıp short-circuit'i gözleyin:
// sayfa bomboş gelir, status code 200 olur, HATA ALMAZSINIZ.
// HAFTA 4 — request'in gövdesini HAM okuyabilmek için arabelleğe alma.
// Model binding gövdeyi bir kez okur ve akış biter; EnableBuffering()
// olmadan geriye sarıp tekrar okuyamayız. Yalnızca öğretim amaçlı.
app.Use(async (context, next) =>
{
    context.Request.EnableBuffering();
    await next();
});

app.Use(async (context, next) =>
{
    Console.WriteLine($"→ GİRİŞ: {context.Request.Method} {context.Request.Path}");
    await next();
    Console.WriteLine($"← ÇIKIŞ: {context.Response.StatusCode}");
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// DOĞRU SIRA: Routing → Authentication → Authorization
// UseAuthorization'ı UseRouting'den ÖNCE koyarsanız bugün bir şey fark etmezsiniz;
// [Authorize] taşıyan bir action'a gelen request ise 500 ile düşer (Hafta 7'de ölçüldü):
//   InvalidOperationException: Endpoint … contains authorization metadata,
//   but a middleware was not found that supports authorization.
app.UseRouting();

// HAFTA 12 — Authentication: "kimsin?" (Hafta 12 ders notu bölüm 3.5).
// Her request'te cookie'yi okur, çözer ve HttpContext.User'ı kurar. Authorization ise
// "neye izinlisin?" diye sorar ve cevabı User'a bakarak verir: ÖNCE kim, SONRA izin.
// Ters sırada Authorization, User henüz boşken karar verir: giriş yapmış kullanıcı
// [Authorize] bir sayfaya gidince yine Giris'e yollanır, menü ise "Çıkış" der (Hafta 12 ölçüm).
// Not: satırı hiç yazmasanız da çalışır — .NET Authentication servisini görünce middleware'i
// hattın başına KENDİSİ ekler (ölçüldü). Yazınca yeri sizin yazdığınız yerdir; sıra o zaman önemlidir.
// TODO 12.1 · Authentication ile Authorization'ın sırasını düzeltin: önce kimlik, sonra yetki
//      ipucu: Hafta 12 ders notu bölüm 3.5 — `app.UseAuthentication();` `app.UseAuthorization();`'dan ÖNCE. Ters sırada giriş yapın ve /Favori'ye gidin: menü "Çıkış" der, sayfa sizi yine Giris'e yollar
app.UseAuthorization();
app.UseAuthentication();

// HAFTA 7 — Session middleware'i (Hafta 7 ders notu bölüm 3.3).
// Kural: session'ı OKUYAN her şey bu satırdan SONRA gelir. Kendi middleware'iniz
// session'a bu satırdan önce dokunursa "Session has not been configured" ile 500 alırsınız.
app.UseSession();

app.MapStaticAssets();

// {id:int?} — route kısıtı (ders notu bölüm 3.3).
// Kısıt sayesinde /Kitap/Detay/abc bu route'a EŞLEŞMEZ ve temiz bir 404 alırsınız.
// Kısıtı kaldırıp deneyin: "abc" değeri int'e çevrilemediği için farklı bir hata çıkar.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id:int?}")
    .WithStaticAssets();

// HAFTA 12 — Identity.UI'nin hazır sayfaları Razor Pages'tir (Hafta 12 ders notu bölüm 4.1).
// Bu satır onları adreslere bağlar: /Identity/Account/Login, /Identity/Account/Register …
app.MapRazorPages();

app.Run();
