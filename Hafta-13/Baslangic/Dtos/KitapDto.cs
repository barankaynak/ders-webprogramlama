using System.ComponentModel.DataAnnotations;

namespace KampusKitap.Dtos;

/// <summary>
/// HAFTA 13 — API'nin DIŞARIYA verdiği kitap (Hafta 13 ders notu bölüm 2.4).
/// DTO (Data Transfer Object): yalnızca taşınacak alanlar. Entity'yi (Models/Kitap) doğrudan
/// döndürmeyiz, çünkü:
///   · Kitap.Kategori.Kitaplar geri Kitap'a döner: JSON'a yazarken döngü → 500 (ölçüldü)
///   · Onayli gibi iç alanlar istemciye sızar; tablo değişince sözleşme de değişir
/// Kategori burada bir NESNE değil, yalnızca adı: istemcinin ihtiyacı bu kadar.
/// record → kurucu, eşitlik ve ToString hazır; DTO için yeterli.
/// </summary>
public record KitapDto(int Id, string Baslik, string Yazar, decimal Fiyat, string Kategori);

/// <summary>
/// HAFTA 13 — API'ye YAZARKEN (POST, PUT) gelen kitap.
/// Id yok: Id'yi veritabanı verir. Onayli yok: istemci onu gönderse de bağlanacak alan yok
/// (Hafta 4'teki over-posting'in API'deki karşılığı).
/// Validation attribute'leri Hafta 6'daki gibi çalışır; [ApiController] geçersiz modeli
/// action'a hiç sokmadan 400 ile geri çevirir (ders notu bölüm 2.2).
/// </summary>
public class KitapYazDto
{
    [Required(ErrorMessage = "Başlık zorunludur.")]
    [StringLength(200)]
    public string Baslik { get; set; } = "";

    [Required(ErrorMessage = "Yazar zorunludur.")]
    [StringLength(100)]
    public string Yazar { get; set; } = "";

    [Range(1, 10000, ErrorMessage = "Fiyat 1 ile 10000 arasında olmalı.")]
    public decimal Fiyat { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Bir kategori seçin.")]
    public int KategoriId { get; set; }
}
