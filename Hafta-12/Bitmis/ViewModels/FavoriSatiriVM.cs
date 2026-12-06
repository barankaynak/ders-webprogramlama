namespace KampusKitap.ViewModels;

/// <summary>
/// HAFTA 12 — /Favori listesinin bir satırı (Hafta 12 ders notu bölüm 5.3).
/// Kimin favorisi olduğunu da taşıyor: Başlangıç'ta (TODO 12.7 boşken) listede başkalarının
/// satırları görünür ve bu sütun hangisinin kime ait olduğunu gösterir.
/// </summary>
public class FavoriSatiriVM
{
    public int Id { get; set; }
    public int KitapId { get; set; }
    public string Baslik { get; set; } = "";
    public string Sahibi { get; set; } = "";
    public DateTime Eklendi { get; set; }
}
