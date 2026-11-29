using System.Globalization;
using System.Text.Json;

namespace Swasana.Services;

public record Gempa(DateTimeOffset Waktu, double Magnitudo, string Kedalaman, string Wilayah, string Potensi, string Dirasakan, string Shakemap = "")
{
    // Peta guncangan (shakemap) BMKG, hanya ada pada gempa terbaru
    public string? UrlShakemap => Shakemap.Length > 0 ? "https://data.bmkg.go.id/DataMKG/TEWS/" + Shakemap : null;

    public bool BerpotensiTsunami =>
        Potensi.Contains("berpotensi tsunami", StringComparison.OrdinalIgnoreCase) && !Potensi.StartsWith("Tidak", StringComparison.OrdinalIgnoreCase);
}

// Data gempa terbuka BMKG (data.bmkg.go.id), tanpa API key. Wajib mencantumkan BMKG sebagai sumber.
public static class GempaBmkg
{
    private const string Dasar = "https://data.bmkg.go.id/DataMKG/TEWS/";
    private static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

    // Gempa terbaru (berapa pun magnitudonya)
    public static async Task<Gempa> TerbaruAsync() =>
        Baca(await http.GetStringAsync(Dasar + "autogempa.json").ConfigureAwait(false)).Single();

    // 15 gempa terbaru dengan magnitudo 5 ke atas
    public static async Task<List<Gempa>> TerkiniAsync() =>
        Baca(await http.GetStringAsync(Dasar + "gempaterkini.json").ConfigureAwait(false));

    // "gempa" bisa berupa satu objek (autogempa) atau array (gempaterkini)
    public static List<Gempa> Baca(string json)
    {
        var g = JsonDocument.Parse(json).RootElement.GetProperty("Infogempa").GetProperty("gempa");
        var daftar = g.ValueKind == JsonValueKind.Array ? g.EnumerateArray().ToList() : new List<JsonElement> { g };
        return daftar.Select(e => new Gempa(
            DateTimeOffset.Parse(Teks(e, "DateTime"), CultureInfo.InvariantCulture),
            double.Parse(Teks(e, "Magnitude"), CultureInfo.InvariantCulture),
            Teks(e, "Kedalaman"), Teks(e, "Wilayah"), Teks(e, "Potensi"), Teks(e, "Dirasakan"), Teks(e, "Shakemap"))).ToList();
    }

    private static string Teks(JsonElement e, string nama) =>
        e.TryGetProperty(nama, out var v) ? v.GetString() ?? "" : "";
}
