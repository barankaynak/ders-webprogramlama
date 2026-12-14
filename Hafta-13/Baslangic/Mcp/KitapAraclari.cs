using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using KampusKitap.Data;
using KampusKitap.Dtos;

namespace KampusKitap.Mcp;

/// <summary>
/// HAFTA 13 — MCP araçları (Hafta 13 ders notu bölüm 5).
///
/// Web API'de istemci adresleri ÖNCEDEN bilir (/api/kitaplar/5). MCP'de istemci önce
/// "neler yapabiliyorsun?" diye sorar (tools/list); bu sınıftaki her [McpServerTool] metodu
/// adıyla, AÇIKLAMASIYLA ve parametrelerinin şemasıyla o listede çıkar. Açıklamaları bir
/// yapay zekâ asistanı okur ve hangi aracı ne zaman çağıracağına onlara bakarak karar verir.
///
/// [McpServerToolType] → bu sınıfta araç var. Program.cs'deki WithToolsFromAssembly() onu bulur.
/// Kurucu DI'dan gelir: KitaplarController gibi context'i ister (her çağrıya bir scope).
///
/// Araçların hepsi YALNIZCA OKUR (ReadOnly = true). Bir aracı yayınlamak onu /mcp adresine gelen
/// HERKESE açmaktır: bu endpoint'te giriş istenmiyor (ölçüldü). Yazan bir araç eklenecekse
/// önce yetki (bölüm 5.6).
/// </summary>
[McpServerToolType]
public class KitapAraclari
{
    private readonly KampusKitapContext _db;

    public KitapAraclari(KampusKitapContext db)
    {
        _db = db;
    }

    // TODO 13.9 · Metodu bir MCP aracı yapın: `[McpServerTool]` ve `[Description]`
    //      ipucu: Hafta 13 ders notu bölüm 5.4 — `[McpServerTool(Name = "kitap_ara", ReadOnly = true), Description("…")]`. Boşken istemcinin 6. adımında listede yalnızca kategorileri_listele görünür: "kitap_ara listede yok"
    public async Task<List<KitapDto>> KitapAra(
        [Description("Aranacak metin; büyük-küçük harfe duyarlıdır. Örnek: Atay")] string metin)
    {
        return await _db.Kitaplar
            .Where(k => k.Baslik.Contains(metin) || k.Yazar.Contains(metin))
            .OrderBy(k => k.Baslik)
            .Select(k => new KitapDto(k.Id, k.Baslik, k.Yazar, k.Fiyat, k.Kategori!.Ad))
            .ToListAsync();
    }

    [McpServerTool(Name = "kategorileri_listele", ReadOnly = true)]
    [Description("Mağazadaki kategorileri ve her kategorideki kitap sayısını verir.")]
    public async Task<List<string>> KategorileriListele()
    {
        return await _db.Kategoriler
            .OrderBy(k => k.Ad)
            .Select(k => k.Ad + " (" + k.Kitaplar.Count + " kitap)")
            .ToListAsync();
    }
}
