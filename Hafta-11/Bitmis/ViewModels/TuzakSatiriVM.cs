namespace KampusKitap.ViewModels;

/// <summary>HAFTA 11 — /Kitap/Tuzak listesinin bir satırı: kitabın başlığı ve kategorisinin adı.
/// Listeyi controller hazırlar; view yalnızca gösterir (Hafta 11 ders notu bölüm 3.1).</summary>
public class TuzakSatiriVM
{
    public string Baslik { get; set; } = "";
    public string? Kategori { get; set; }
}
