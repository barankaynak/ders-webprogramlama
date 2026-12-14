using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// =================================================================
// HAFTA 13 — KampusKitap API'sinin istemcisi (Hafta 13 ders notu bölüm 3)
//
// Bir mobil uygulamanın ya da başka bir sunucunun yapacağını yapar: adresleri bilir,
// JSON gönderir, JSON okur, durum kodlarına bakar. Altı adım sırayla çalışır.
// Sunucunun adresi Properties/launchSettings.json'dan gelir (commandLineArgs).
// =================================================================

var adres = args.Length > 0 ? args[0] : "http://localhost:5072/";

// HttpClient: HTTP request'lerini gönderen nesne. BaseAddress verince adresleri göreli yazarız.
// Gerçek bir web uygulamasında new yerine IHttpClientFactory ile DI'dan alınır (bölüm 3.4).
using var http = new HttpClient { BaseAddress = new Uri(adres) };

try
{
    Baslik("1. Kitapları listele — GET /api/kitaplar");
    // TODO 13.5 · Kitap listesini API'den okuyun: `GetFromJsonAsync<List<KitapDto>>`
    //      ipucu: Hafta 13 ders notu bölüm 3.2 — `await http.GetFromJsonAsync<List<KitapDto>>("api/kitaplar")`. GET gönderir, cevabın 2xx olduğunu denetler, JSON'u listeye çevirir. Boşken 1. adım "0 kitap" yazar
    var kitaplar = new List<KitapDto>();
    Console.WriteLine($"  {kitaplar.Count} kitap");
    foreach (var k in kitaplar)
        Console.WriteLine($"  {k.Id,3}  {k.Baslik,-30} {k.Yazar,-18} {k.Fiyat,8:N2} TL");

    Baslik("2. Olmayan kitap — GET /api/kitaplar/999");
    // GetFromJsonAsync 404'te hata fırlatır; durum koduna bakmak için GetAsync.
    var cevap = await http.GetAsync("api/kitaplar/999");
    Yaz(cevap);

    Baslik("3. Token'sız ekleme — POST /api/kitaplar");
    var yeni = new KitapYaz("İstemciden Gelen Kitap", "Konsol", 99, 1);
    cevap = await http.PostAsJsonAsync("api/kitaplar", yeni);   // gövde: JSON, Content-Type: application/json
    Yaz(cevap);
    if (cevap.IsSuccessStatusCode)
    {
        // Yazma kapısı açık (TODO 13.6): eklenen kitabı geri silip veriyi temiz bırakıyoruz.
        var eklenen = await cevap.Content.ReadFromJsonAsync<KitapDto>();
        Console.WriteLine($"  ⚠ Token'sız kitap eklendi (Id {eklenen!.Id}). Kapı herkese açık!");
        await http.DeleteAsync($"api/kitaplar/{eklenen.Id}");
    }

    Baslik("4. Giriş — POST /api/hesap/login");
    // Cookie değil token: response'taki accessToken'ı biz saklarız, biz göndeririz.
    cevap = await http.PostAsJsonAsync("api/hesap/login",
        new { email = "admin@kampus.test", password = "Kampus2026" });
    Yaz(cevap);
    var token = await cevap.Content.ReadFromJsonAsync<TokenCevabi>();
    Console.WriteLine($"  token: {token!.AccessToken[..24]}…  ({token.ExpiresIn} saniye geçerli)");

    // TODO 13.7 · Token'ı her request'e ekleyin: `Authorization: Bearer …` başlığı
    //      ipucu: Hafta 13 ders notu bölüm 4.3 — `http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);` TODO 13.6'dan sonra boşken 5. adım 401 alır

    Baslik("5. Token'la ekle, sonra sil — POST ve DELETE");
    cevap = await http.PostAsJsonAsync("api/kitaplar", yeni);
    Yaz(cevap);
    if (cevap.IsSuccessStatusCode)
    {
        var eklenen = await cevap.Content.ReadFromJsonAsync<KitapDto>();
        Console.WriteLine($"  eklendi: {eklenen}");
        Console.WriteLine($"  Location: {cevap.Headers.Location}");
        cevap = await http.DeleteAsync($"api/kitaplar/{eklenen!.Id}");
        Yaz(cevap);
    }

    Baslik("6. MCP — aynı uygulamanın yapay zekâ istemcilerine açılan kapısı: /mcp");
    // MCP istemcisi adresleri BİLMEZ: önce sunucuya hangi araçları olduğunu sorar (tools/list),
    // sonra birini adıyla çağırır (tools/call). Yapay zekâ asistanı da tam olarak bunu yapar;
    // farkı, hangi aracı çağıracağına açıklamaları okuyarak kendisinin karar vermesidir.
    var tasima = new HttpClientTransport(new HttpClientTransportOptions
    {
        Endpoint = new Uri(http.BaseAddress!, "mcp")
    });
    await using var mcp = await McpClient.CreateAsync(tasima);

    var araclar = await mcp.ListToolsAsync();
    foreach (var arac in araclar)
        Console.WriteLine($"  araç: {arac.Name} — {arac.Description}");
    if (!araclar.Any(a => a.Name == "kitap_ara"))
    {
        Console.WriteLine("  ✗ kitap_ara listede yok: sunucu bu aracı yayınlamıyor.");
        return;
    }

    var sonuc = await mcp.CallToolAsync("kitap_ara",
        new Dictionary<string, object?> { ["metin"] = "Atay" });
    // Aracın cevabı bir METİN parçasıdır (modelin okuyacağı JSON); biz okumak için çeviriyoruz.
    var metin = sonuc.Content.OfType<TextContentBlock>().First().Text;
    Console.WriteLine($"  kitap_ara(\"Atay\") →");
    foreach (var k in JsonSerializer.Deserialize<List<KitapDto>>(metin, JsonSerializerOptions.Web) ?? [])
        Console.WriteLine($"    {k.Baslik} · {k.Yazar} · {k.Fiyat:N2} TL");
}
catch (HttpRequestException e)
{
    Console.WriteLine();
    if (e.StatusCode is null)
    {
        // Response hiç gelmedi: sunucu kapalı ya da adres yanlış.
        Console.WriteLine($"✗ Bağlantı kurulamadı: {e.Message}");
        Console.WriteLine($"  KampusKitap {adres} adresinde çalışıyor mu?");
    }
    else
    {
        // Response geldi ama 2xx değil (GetFromJsonAsync ve MCP istemcisi bunu hata sayar).
        Console.WriteLine($"✗ Sunucu {(int)e.StatusCode} {e.StatusCode} döndürdü: {e.Message}");
    }
}

static void Baslik(string metin)
{
    Console.WriteLine();
    Console.WriteLine(metin);
}

static void Yaz(HttpResponseMessage cevap) =>
    Console.WriteLine($"  {(int)cevap.StatusCode} {cevap.StatusCode}");

// İstemcinin KENDİ sınıfları. Sunucudaki KitapDto'yu tanımaz; JSON'daki alan adları tutsun yeter
// (büyük-küçük harf farkı önemsiz: GetFromJsonAsync web varsayılanlarıyla okur).
record KitapDto(int Id, string Baslik, string Yazar, decimal Fiyat, string Kategori);
record KitapYaz(string Baslik, string Yazar, decimal Fiyat, int KategoriId);
record TokenCevabi(string AccessToken, int ExpiresIn);
