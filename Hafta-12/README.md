# Hafta 12 — Kimlik ve Yetki: ASP.NET Core Identity

| | |
|---|---|
| 📄 **Ders notu** | [H12-Ders-Notu.pdf](../PDF/H12-Ders-Notu.pdf) — *sınav kapsamı* |
| 🔧 **Uygulama** | [H12-Uygulama.pdf](../PDF/H12-Uygulama.pdf) — derste yapılanların dökümü |
| 📚 **Detay** | [H12-Detay.pdf](../PDF/H12-Detay.pdf) — *sınav kapsamı DIŞI* |

---

## Bu haftanın konusu

- **Authentication ↔ authorization** — "kimsin?" ve "neye izinlisin?"; challenge (→ `/Hesap/Giris`) ve forbid (→ `/Hesap/Yasak`)
- **Kimlik cookie'si** — giriş bir kez, kimlik her request'te; Data Protection ile şifreli ve imzalı; değiştirilen cookie ile kullanıcı anonim
- **Claim ve `User`** — `ClaimsPrincipal`; `name`, `role`, `nameidentifier`; claim'ler girişte yazılır, rol değişikliği yeniden girişte görünür
- **Parola** — saklanmaz; hash ve salt: aynı parola, farklı hash
- **Identity'yi kurmak** — paketler, `IdentityDbContext`, `AddDefaultIdentity` + `AddRoles` + `AddEntityFrameworkStores`, parola politikası, middleware sırası, `Kimlik` migration'ı
- **Hesap işlemleri** — hazır sayfalar ve scaffolding; `UserManager` ile kayıt, `SignInManager` ile giriş ve çıkış; `returnUrl` ve open redirect; kilitleme
- **Yetkilendirme** — `[Authorize]`, `[AllowAnonymous]`, `[Authorize(Roles = "Admin")]`; menü `_LoginPartial`'da
- **Kullanıcıya ait veri** — Favorilerim: her sorgu sahibine göre süzülür; **IDOR** ve neden `[Authorize]`'ın onu engellemediği

🧩 **Haftanın ilkesi — Kimliği sunucu yazar, yetkiyi her action kendisi sorar.**
Giriş var mı (`[Authorize]`), rol yetiyor mu (`Roles`), bu satır bu kullanıcının mı (sorgudaki
`KullaniciId`). Bağlantıyı gizlemek bu soruların hiçbirini sormaz.

> **Haftanın tek cümlelik özeti:** Hafta 7'de rol, kullanıcının değiştirebildiği bir cookie'deydi; bu
> hafta kimliği sunucu şifreleyip yazıyor — ama giriş yapmış olmak, her sayfaya ve her satıra izinli
> olmak demek değil.

---

## İki proje: Başlangıç ve Bitmiş

| Klasör | Ne | Port |
|---|---|---|
| **`Baslangic/`** | **Buradan başlayın.** Haftanın konusu olan yerler boş bırakıldı ve **`TODO 12.x`** ile işaretlendi. Proje derlenir ve Identity kurulu gelir; `Migrations/` içinde Hafta 10–11'in `Ilk` ve `KategoriIliskisi` migration'ları var. `Kimlik` migration'ını siz üreteceksiniz — o zamana kadar veritabanına giden sayfalar *no such table* verir. | `5072` |
| **`Bitmis/`** | Aynı projenin tamamlanmış hâli. Doldurulmuş her yerin üstünde **`✔ TODO 12.x`** izi var. `Migrations/` hazır; **ilk çalıştırmadan önce bir kez `Update-Database`** gerekir. | `5073` |

```bash
cd Bitmis                    # karşılaştırmak için
dotnet build                 # komut satırında ilk kez: önce derleyin
dotnet ef database update    # kampuskitap.db oluşur (Visual Studio'da: Update-Database)
dotnet run                   # → http://localhost:5073 · ilk açılışta roller ve deneme kullanıcıları oluşur
```

**Deneme kullanıcıları** (yalnızca Development'ta, `appsettings.Development.json`):

| E-posta | Rol | Parola |
|---|---|---|
| `admin@kampus.test` | Admin | `Kampus2026` |
| `uye@kampus.test` | Uye | `Kampus2026` |

> ⚠️ **Önce Bitmiş'e bakmayın.** Boşluğu kendiniz doldurduğunuzda neyin değiştiğini
> görürsünüz; hazır çözümü okuduğunuzda yalnızca sonucu görürsünüz.
>
> 📘 Bu hafta Microsoft'un ASP.NET Core belgesinin **Security and Identity** bölümünü izler:
> *Introduction to Identity*, *Configure Identity*, *Scaffold Identity*, *Authorization* —
> <https://learn.microsoft.com/aspnet/core/security/>
>
> 🔒 Deneme parolası yalnızca ders içindir. Gerçek bir uygulamada yönetici parolası kaynak koda
> ve depoya yazılmaz.

### Doldurulacak yerler

Editörde **`TODO 12.`** diye aratın. Bu haftanın aracı **tarayıcının geliştirici araçları** (F12):
*Application → Cookies*'te `.AspNetCore.Identity.Application` cookie'si, *Network*'te 302'lerin
`Location` başlığı. Uygulama B için iki tarayıcı penceresi açın (biri gizli): biri `uye`, öteki `admin`.

<!-- GOREVLER-BAS -->
| Görev | Ne yapılacak | Dosya | Doldurunca ne görülür |
|---|---|---|---|
| **TODO 12.1** | Authentication ile Authorization'ın sırasını düzeltin: önce kimlik, sonra yetki | `Program.cs` | Hafta 12 ders notu bölüm 3.5 — `app.UseAuthentication();` `app.UseAuthorization();`'dan ÖNCE. Ters sırada giriş yapın ve /Favori'ye gidin: menü "Çıkış" der, sayfa sizi yine Giris'e yollar |
| **TODO 12.2** | Kullanıcıyı oluşturun, Uye rolüne ekleyin ve oturum açın | `Controllers/HesapController.cs` | Hafta 12 ders notu bölüm 4.2 — `await _kullanicilar.CreateAsync(kullanici, girdi.Parola)`; sonuç başarısızsa `sonuc.Errors` ModelState'e; sonra `AddToRoleAsync(kullanici, "Uye")` ve `_oturum.SignInAsync(kullanici, isPersistent: false)` |
| **TODO 12.3** | E-posta ve parolayı deneyin; doğruysa cookie verilir | `Controllers/HesapController.cs` | Hafta 12 ders notu bölüm 4.3 — `await _oturum.PasswordSignInAsync(girdi.Eposta, girdi.Parola, girdi.BeniHatirla, lockoutOnFailure: true)`; `sonuc.Succeeded` ise returnUrl'ye (yalnızca `Url.IsLocalUrl` ise), `sonuc.IsLockedOut` ise kilit mesajı |
| **TODO 12.4** | Menüyü kullanıcıya göre değiştirin: giriş yaptıysa adı, Favorilerim ve Çıkış; yapmadıysa Giriş ve Kayıt | `Views/Shared/_LoginPartial.cshtml` | Hafta 12 ders notu bölüm 5.5 — `User.Identity?.IsAuthenticated == true`, `User.Identity.Name`, `User.IsInRole("Admin")`; Çıkış bir POST formudur |
| **TODO 12.5** | Düzenleme ve silmeyi yalnızca Admin rolüne açın (dört action'ın hepsi) | `Controllers/KitapController.cs` | Hafta 12 ders notu bölüm 5.2 — `[Authorize(Roles = "Admin")]`. Boşken uye@kampus.test ile girip /Kitap/Duzenle/3'ü elle yazın: bağlantı gizli, kapı açık |
| **TODO 12.6** | Bu sayfayı yalnızca giriş yapmış kullanıcıya açın | `Controllers/HesapController.cs` | Hafta 12 ders notu bölüm 5.1 — action'ın üstüne `[Authorize]`; giriş yapmadan açınca /Hesap/Giris?ReturnUrl=%2FHesap%2FKimim'e yönlenir |
| **TODO 12.7** | Listeyi yalnızca giriş yapan kullanıcının favorileriyle sınırlayın | `Controllers/FavoriController.cs` | Hafta 12 ders notu bölüm 5.3 — sorguya `.Where(f => f.KullaniciId == KullaniciId)` ekleyin. Boşken iki kullanıcıyla deneyin: herkes herkesin listesini görür |
| **TODO 12.8** | Satırı sahibine göre bulun: başkasının favorisi silinemesin | `Controllers/FavoriController.cs` | Hafta 12 ders notu bölüm 5.4 — `FirstOrDefaultAsync(f => f.Id == id && f.KullaniciId == KullaniciId)`; bulunamazsa `NotFound()` |
<!-- GOREVLER-SON -->

### Bu hafta eklenenler

| Dosya | Ne için |
|---|---|
| `KampusKitap.csproj` | `Microsoft.AspNetCore.Identity.EntityFrameworkCore` ve `Microsoft.AspNetCore.Identity.UI`, 10.0.15 |
| `Data/KampusKitapContext.cs` | Taban sınıf `IdentityDbContext`; `DbSet<Favori> Favoriler`; `base.OnModelCreating` ilk satır |
| `Program.cs` | `AddDefaultIdentity` + `AddRoles` + `AddEntityFrameworkStores`, parola politikası, `ConfigureApplicationCookie`, `UseAuthentication`, `MapRazorPages` — TODO 12.1 |
| `Data/KimlikTohumu.cs` | Açılışta `Admin` ve `Uye` rolleri, iki deneme kullanıcısı |
| `Migrations/…_Kimlik.cs` (yalnızca Bitmiş) | Üçüncü migration: yedi `AspNet…` tablosu ve `Favoriler` |
| `Controllers/HesapController.cs`, `Views/Hesap/*`, `ViewModels/KayitVM.cs`, `GirisVM.cs` | Kayıt, giriş, çıkış, Kimim (claim'ler), Yasak — TODO 12.2, 12.3, 12.6 |
| `Views/Shared/_LoginPartial.cshtml` | Menünün sağı: giriş yaptıysa e-posta, Favorilerim, Çıkış — TODO 12.4 |
| `Controllers/KitapController.cs`, `Views/Kitap/Detay.cshtml` | Düzenle ve Sil yalnızca Admin'e — TODO 12.5; Detay'da "☆ Favorilere ekle" |
| `Models/Favori.cs`, `Controllers/FavoriController.cs`, `Views/Favori/Index.cshtml` | Favorilerim: sahibine göre süzülen liste, sahibine göre silme — TODO 12.7, 12.8 |

### Denemeye değer adresler

| Adres | Ne gösteriyor |
|---|---|
| `/Favori` (anonim) | `302 /Hesap/Giris?ReturnUrl=%2FFavori` — challenge |
| `/Kitap/Duzenle/3` (uye) | `302 /Hesap/Yasak?…` — forbid; admin ile 200 |
| `/Hesap/Kimim` | Cookie'deki claim'ler: `nameidentifier`, `name`, `role` … — veritabanına gitmez |
| `/Identity/Account/Login`, `/Identity/Account/Register` | Identity.UI'nin hazır sayfaları: aynı tablo, aynı cookie |
| `/Kitap/Detay/3` (uye ve admin) | Düzenle ve Sil yalnızca admin'in HTML'inde |
| `/Favori` (uye ve admin, iki pencere) | Herkes yalnızca kendi favorilerini görür; konsolda `WHERE "f"."KullaniciId" = @KullaniciId` |

---

## 🧪 Kendiniz deneyin — kodu kasten bozun

Bunları **Bitmiş** projenin bir kopyasında deneyin.

| Deneme | Nerede | Beklenen |
|---|---|---|
| `UseAuthorization` ile `UseAuthentication`'ın yerini değiştirin | `Program.cs` | Giriş olur, menü "Çıkış" der; ama `/Favori` ve `/Hesap/Kimim` yine Giris'e yollar |
| `app.UseAuthentication();` satırını tamamen silin | `Program.cs` | **Her şey çalışır**: .NET middleware'i kendisi ekler (ders notu bölüm 3.5) |
| `[Authorize]`'ı `HesapController` sınıfının üstüne yazın | `HesapController.cs` | Anonim `/Favori` → tarayıcı `ERR_TOO_MANY_REDIRECTS`; adres çubuğunda `ReturnUrl` iç içe uzar |
| `.AddRoles<IdentityRole>()` satırını silin | `Program.cs` | Açılışta: *No service for type 'RoleManager`1[IdentityRole]' has been registered.* |
| `base.OnModelCreating(modelBuilder);` satırını silip `Add-Migration Deneme` | `KampusKitapContext.cs` | *The entity type 'IdentityPasskeyData' requires a primary key to be defined.* |
| Cookie'nin değerinden bir karakteri F12'de değiştirin | tarayıcı | `/Hesap/Kimim` → Giris'e: kullanıcı anonim, hata yok |
| uye girişliyken veritabanında ona Admin rolü ekleyin | `AspNetUserRoles` | `/Kitap/Duzenle/3` yine Yasak; çıkış + yeniden giriş → 200 |
| `Sil`'de sorguyu `FindAsync(id)` yapın; uye ile admin'in favorisinin Id'sini gönderin | `FavoriController.cs` | admin'in favorisi silinir (IDOR) — `[Authorize]` varken |

---

## 🏠 Ev görevi

0. **Başlangıç** projesinde **TODO 12.1 – 12.8**'i tamamlayın; `Kimlik` migration'ını kendiniz
   üretin ve hangi tabloların geldiğini açıklayın.
1. Kendi projenize ASP.NET Core Identity'yi kurun (paketler, `IdentityDbContext`, `AddDefaultIdentity`
   + `AddRoles`, middleware sırası, migration).
2. İki rol tanımlayın ve birini bir kullanıcıya atayın (açılışta `RoleManager` ile ya da bir yönetim
   sayfasından).
3. Bir sayfayı bu role kilitleyin (`[Authorize(Roles = "…")]`) ve menüdeki bağlantısını yalnızca o
   role gösterin.
4. **Menüden gizlemenin yetmediğini** gösterin: kilit yokken adresi elle yazan rolsüz kullanıcı
   sayfayı açar (ekran görüntüsü 1), kilit varken Yasak sayfasına düşer (ekran görüntüsü 2).

**Teslim:** proje klasörü (`*.db` hariç) + 4. maddenin iki ekran görüntüsü (adres çubuğu görünsün) +
şu soruya **iki cümlelik** cevap: *"[Authorize] neden IDOR'u engellemez?"*

---

## 🔜 Gelecek hafta: Web API ve MCP

Uygulamamız artık kimin kim olduğunu biliyor, kime neyin açık olduğuna karar veriyor. Ama yalnızca
tarayıcıyla konuşuyor: her cevap bir HTML sayfası. Gelecek hafta aynı veriyi **JSON** olarak veren
controller'lar: bir mobil uygulamanın, başka bir sunucunun ya da bir yapay zekâ asistanının (MCP)
kullanabileceği bir arayüz. Kimlik orada cookie ile değil **token** ile taşınır.

**Düşünerek gelin:** `/Favori` sayfasını bir mobil uygulama kullanmak isteseydi HTML'in hangi kısmı
ona gereksiz olurdu? Cookie'yi kendiliğinden göndermeyen bir istemci kim olduğunu nasıl söylerdi?
