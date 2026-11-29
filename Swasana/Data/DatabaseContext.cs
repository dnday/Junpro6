using System.Data;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Swasana.Data;

// Gagal mengakses database lewat Supabase (jaringan, ditolak RLS, data tidak valid, dsb.)
public class DatabaseException : Exception
{
    public string? Kode { get; }
    public DatabaseException(string pesan, string? kode = null, Exception? inner = null) : base(pesan, inner) { Kode = kode; }
}

// Satu-satunya class yang tahu cara bicara ke database.
// Aplikasi tidak lagi memegang password database: semua akses lewat Supabase REST API (PostgREST)
// dengan anon key (memang aman untuk publik) + token login pengguna dari Supabase Auth.
// Row Level Security di database memastikan tiap pengguna hanya bisa membaca/mengubah datanya sendiri.
// Encapsulation: alamat, key, dan token private; class lain hanya memakai get/post/patch dan method akun.
public class DatabaseContext
{
    private static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

    private readonly string url;
    private readonly string anonKey;
    private string? accessToken;
    private string? refreshToken;

    public DatabaseContext(string url, string anonKey)
    {
        this.url = url.TrimEnd('/');
        this.anonKey = anonKey;
    }

    public bool SudahMasuk => accessToken != null;

    // ===== Akun (Supabase Auth) =====
    // Username dipetakan ke email buatan supaya pengguna tetap cukup mengingat username + password.
    public static string EmailDari(string username) => username.ToLowerInvariant() + "@swasana.app";

    public void masuk(string username, string password) =>
        SimpanSesi(KirimAuth(HttpMethod.Post, "token?grant_type=password", new { email = EmailDari(username), password }));

    public void daftar(string username, string password)
    {
        var hasil = KirimAuth(HttpMethod.Post, "signup", new { email = EmailDari(username), password });
        if (!hasil.TryGetProperty("access_token", out _))
            throw new DatabaseException("Akun dibuat, tetapi Supabase meminta konfirmasi email. Matikan \"Confirm email\" di pengaturan Auth Supabase.");
        SimpanSesi(hasil);
    }

    public void gantiPassword(string passwordBaru) =>
        Kirim(HttpMethod.Put, url + "/auth/v1/user", new { password = passwordBaru }, ulangSetelahRefresh: true);

    // ===== Data (PostgREST) =====
    // path contoh: "locations?user_id=eq.3&order=location_id". Hasil JSON diubah ke DataSet supaya
    // repository tetap memetakan baris dengan MapRow(DataRow). Objek bertingkat (relasi) diratakan.
    public DataSet get(string path) => KeDataSet(Kirim(HttpMethod.Get, url + "/rest/v1/" + path, null, ulangSetelahRefresh: true));

    // INSERT, mengembalikan baris yang baru dibuat (berisi id dari database)
    public DataSet post(string tabel, object data) => KeDataSet(Kirim(HttpMethod.Post, url + "/rest/v1/" + tabel, data, ulangSetelahRefresh: true));

    // UPDATE baris yang cocok dengan filter
    public DataSet patch(string path, object data) => KeDataSet(Kirim(HttpMethod.Patch, url + "/rest/v1/" + path, data, ulangSetelahRefresh: true));

    // Nilai dari pengguna di-encode supaya tidak bisa mengubah susunan filter (mirip parameterized query)
    public static string Nilai(string teks) => Uri.EscapeDataString(teks);

    private JsonElement KirimAuth(HttpMethod metode, string endpoint, object isi) =>
        Kirim(metode, url + "/auth/v1/" + endpoint, isi, ulangSetelahRefresh: false);

    private JsonElement Kirim(HttpMethod metode, string alamat, object? isi, bool ulangSetelahRefresh)
    {
        using var respons = KirimSekali(metode, alamat, isi);
        // Token login berlaku 1 jam: kalau kedaluwarsa, perbarui sekali lalu ulangi permintaan
        if (respons.StatusCode == HttpStatusCode.Unauthorized && ulangSetelahRefresh && refreshToken != null)
        {
            SimpanSesi(KirimAuth(HttpMethod.Post, "token?grant_type=refresh_token", new { refresh_token = refreshToken }));
            using var ulang = KirimSekali(metode, alamat, isi);
            return Baca(ulang);
        }
        return Baca(respons);
    }

    private HttpResponseMessage KirimSekali(HttpMethod metode, string alamat, object? isi)
    {
        var req = new HttpRequestMessage(metode, alamat);
        req.Headers.Add("apikey", anonKey);
        if (accessToken != null) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        req.Headers.Add("Prefer", "return=representation");
        if (isi != null) req.Content = new StringContent(JsonSerializer.Serialize(isi), Encoding.UTF8, "application/json");
        try { return http.Send(req); }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new DatabaseException("Database online tidak bisa dihubungi. Periksa koneksi internet.", null, ex);
        }
    }

    private static JsonElement Baca(HttpResponseMessage respons)
    {
        using var sr = new StreamReader(respons.Content.ReadAsStream());
        var teks = sr.ReadToEnd();
        JsonElement json = teks.Length == 0 ? default : JsonDocument.Parse(teks).RootElement.Clone();
        if (respons.IsSuccessStatusCode) return json;

        string? Ambil(string nama) => json.ValueKind == JsonValueKind.Object && json.TryGetProperty(nama, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        var kode = Ambil("error_code") ?? Ambil("code");
        var pesan = Ambil("msg") ?? Ambil("message") ?? Ambil("error_description") ?? $"Database menolak permintaan ({(int)respons.StatusCode}).";
        throw new DatabaseException(pesan, kode);
    }

    private void SimpanSesi(JsonElement sesi)
    {
        accessToken = sesi.GetProperty("access_token").GetString();
        refreshToken = sesi.GetProperty("refresh_token").GetString();
    }

    public static DataSet KeDataSet(JsonElement json)
    {
        var tabel = new DataTable();
        var baris = json.ValueKind switch
        {
            JsonValueKind.Array => json.EnumerateArray().ToList(),
            JsonValueKind.Object => new List<JsonElement> { json },
            _ => new List<JsonElement>()
        };
        foreach (var b in baris)
        {
            var isi = new Dictionary<string, object>();
            Ratakan(b, isi);
            foreach (var kolom in isi.Keys.Where(k => !tabel.Columns.Contains(k))) tabel.Columns.Add(kolom, typeof(object));
            var row = tabel.NewRow();
            foreach (DataColumn c in tabel.Columns) row[c] = isi.TryGetValue(c.ColumnName, out var v) ? v : DBNull.Value;
            tabel.Rows.Add(row);
        }
        var ds = new DataSet();
        ds.Tables.Add(tabel);
        return ds;
    }

    private static void Ratakan(JsonElement objek, Dictionary<string, object> isi)
    {
        if (objek.ValueKind != JsonValueKind.Object) return;
        foreach (var p in objek.EnumerateObject())
        {
            if (p.Value.ValueKind == JsonValueKind.Object) { Ratakan(p.Value, isi); continue; }   // relasi: kolomnya ikut ke baris induk
            isi[p.Name] = p.Value.ValueKind switch
            {
                JsonValueKind.String => p.Value.GetString()!,
                JsonValueKind.Number => p.Value.TryGetInt64(out var n) ? (object)n : p.Value.GetDecimal(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => DBNull.Value
            };
        }
    }
}
