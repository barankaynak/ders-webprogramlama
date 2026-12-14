using KampusKitap.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KampusKitap.Data;

/// <summary>
/// HAFTA 10 — uygulamanın veritabanına açılan tek kapısı (Hafta 10 ders notu bölüm 4.3).
///
/// DbContext üç iş yapar: veritabanı bağlantısını tutar, okuduğu nesneleri İZLER
/// (change tracking) ve SaveChanges() çağrılınca biriken değişiklikleri SQL'e çevirir.
/// Her DbSet bir tabloya karşılık gelir.
///
/// KitapDeposu.Hepsi listesinin yerini aldı. Veri artık uygulama kapanınca kaybolmuyor:
/// kampuskitap.db dosyasında duruyor.
///
/// HAFTA 12 — taban sınıf DbContext değil IdentityDbContext (Hafta 12 ders notu bölüm 3.2).
/// IdentityDbContext de bir DbContext'tir; üstüne kullanıcı ve rol tablolarının DbSet'lerini
/// getirir: Users (AspNetUsers), Roles (AspNetRoles), UserRoles (AspNetUserRoles), UserClaims …
/// Bizim tablolarımız aynı veritabanında, aynı context'te kalır.
/// </summary>
public class KampusKitapContext : IdentityDbContext
{
    // Hangi provider, hangi bağlantı dizesi? Bunları sınıf bilmez; DI verir
    // (Program.cs'teki AddDbContext — TODO 10.1). Hafta 2'nin kurucu enjeksiyonu.
    public KampusKitapContext(DbContextOptions<KampusKitapContext> options) : base(options) { }

    // Kitap sınıfı → Kitaplar tablosu. Tablonun adını bu özelliğin adı verir.
    public DbSet<Kitap> Kitaplar { get; set; }

    // HAFTA 11 — kategoriler de tabloda: tek doğruluk kaynağı (Hafta 11 ders notu bölüm 1.1).
    public DbSet<Kategori> Kategoriler { get; set; }

    // HAFTA 12 — kullanıcıya ait veri: kim hangi kitabı favorilere ekledi (Hafta 12 ders notu bölüm 5.3).
    public DbSet<Favori> Favoriler { get; set; }

    // Bu sınıf ve entity değiştikçe şema da değişir. Değişikliği veritabanına
    // taşıyan şey migration'dır: önce Add-Migration (kodu üretir), sonra Update-Database (uygular).
    // Migrations/ klasöründe bu şemanın geçmişi: Ilk (Hafta 10) · KategoriIliskisi (Hafta 11) · Kimlik (Hafta 12)
    // KategoriIliskisi: Kategoriler tablosu + Kitaplar.KategoriId → Kategoriler.Id foreign key
    // Kimlik: yedi AspNet… tablosu + Favoriler

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // HAFTA 12 — İLK SATIR: Identity tablolarının yapılandırması tabandadır.
        // Silerseniz Add-Migration durur (Hafta 12 Hata Köşesi, ölçüldü):
        //   The entity type 'IdentityPasskeyData' requires a primary key to be defined.
        base.OnModelCreating(modelBuilder);

        // Seeding: başlangıç verisi (Hafta 10 ders notu bölüm 5.5).
        // Hafta 9'daki KitapDeposu.Hepsi listesinin AYNI 11 kitabı.
        // HasData'daki satırlar migration'a InsertData olarak yazılır; veritabanı
        // ilk kurulduğunda tablo boş kalmaz. Id'leri biz veririz.
        // HAFTA 11 — kategoriler: Hafta 10'daki KitapDeposu.Kategoriler'in aynı üç adı, aynı Id'lerle.
        // Kitapların KategoriId'leri 1–3; foreign key eklenince her biri bir satırı göstermeli.
        modelBuilder.Entity<Kategori>().HasData(
            new Kategori { Id = 1, Ad = "Edebiyat" },
            new Kategori { Id = 2, Ad = "Bilgisayar" },
            new Kategori { Id = 3, Ad = "Bilim kurgu" });

        modelBuilder.Entity<Kitap>().HasData(
            new Kitap { Id = 1,  Baslik = "Suç ve Ceza",          Yazar = "Dostoyevski",      Fiyat = 120, KategoriId = 1 },
            new Kitap { Id = 2,  Baslik = "Tutunamayanlar",       Yazar = "Oğuz Atay",        Fiyat = 180, KategoriId = 1 },
            new Kitap { Id = 3,  Baslik = "Veri Yapıları",        Yazar = "A. Yılmaz",        Fiyat = 240, KategoriId = 2 },
            new Kitap { Id = 4,  Baslik = "Algoritmalara Giriş",  Yazar = "Cormen",           Fiyat = 520, KategoriId = 2 },
            new Kitap { Id = 42, Baslik = "Otostopçunun Galaksi Rehberi", Yazar = "Douglas Adams", Fiyat = 95, KategoriId = 3 },
            new Kitap { Id = 5,  Baslik = "Karamazov Kardeşler",  Yazar = "Dostoyevski",      Fiyat = 210, KategoriId = 1 },
            new Kitap { Id = 6,  Baslik = "Tehlikeli Oyunlar",    Yazar = "Oğuz Atay",        Fiyat = 165, KategoriId = 1 },
            new Kitap { Id = 7,  Baslik = "İnce Memed",           Yazar = "Yaşar Kemal",      Fiyat = 145, KategoriId = 1 },
            new Kitap { Id = 8,  Baslik = "Temiz Kod",            Yazar = "Robert C. Martin", Fiyat = 340, KategoriId = 2 },
            new Kitap { Id = 9,  Baslik = "Vakıf",                Yazar = "Isaac Asimov",     Fiyat = 150, KategoriId = 3 },
            new Kitap { Id = 10, Baslik = "Ben, Robot",           Yazar = "Isaac Asimov",     Fiyat = 110, KategoriId = 3 });
    }
}
