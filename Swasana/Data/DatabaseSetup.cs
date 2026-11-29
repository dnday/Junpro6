using System.Reflection;
using Npgsql;

namespace Swasana.Data;

// Menyiapkan database supaya pengguna tidak perlu menjalankan skrip SQL manual:
// buat database kalau belum ada, lalu jalankan skema (aman diulang).
public static class DatabaseSetup
{
    // Lokasi file koneksi: %APPDATA%\SWASANA\koneksi.txt (per user Windows)
    private static readonly string ConfigPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SWASANA", "koneksi.txt");

    // ponytail: password tersimpan polos di profil user sendiri; enkripsi (DPAPI) kalau aplikasi dipakai bersama
    public static string? LoadConnectionString()
    {
        var fromEnv = Environment.GetEnvironmentVariable("SWASANA_DB");
        if (!string.IsNullOrWhiteSpace(fromEnv)) return fromEnv;
        if (File.Exists(ConfigPath)) return File.ReadAllText(ConfigPath).Trim();
        return KoneksiBawaan;   // tanpa pengaturan sendiri -> database online bawaan (kalau ditanam saat build)
    }

    // Koneksi database online bawaan yang ditanam di exe (null kalau exe dibuat tanpa file koneksi-bawaan.txt)
    public static string? KoneksiBawaan { get; } = BacaResource("koneksi-bawaan.txt")?.Trim();

    // Kembali ke database bawaan: hapus pengaturan koneksi milik pengguna
    public static void HapusPengaturan()
    {
        if (File.Exists(ConfigPath)) File.Delete(ConfigPath);
    }

    public static void SaveConnectionString(string connectionString)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath)!);
        File.WriteAllText(ConfigPath, connectionString);
    }

    // Server di komputer sendiri tidak wajib SSL; server online (mis. Supabase) wajib terenkripsi
    public static SslMode PilihSsl(string host) =>
        host is "localhost" or "127.0.0.1" or "::1" ? SslMode.Prefer : SslMode.Require;

    // Membaca teks koneksi yang ditempel ke kolom Host, dalam dua format:
    //   URI Supabase       : postgresql://user:password@host:5432/postgres
    //   connection string  : Host=...;Port=5432;Database=postgres;Username=...;Password=...;SSL Mode=Require
    // Password berupa placeholder ([YOUR-PASSWORD]) diabaikan supaya diisi sendiri.
    public static NpgsqlConnectionStringBuilder? BacaUri(string teks)
    {
        teks = teks.Trim();
        if (teks.Contains('=') && teks.Contains(';'))
        {
            try
            {
                var b = new NpgsqlConnectionStringBuilder(teks);
                if (string.IsNullOrEmpty(b.Host)) return null;
                if (b.Password?.StartsWith("[") == true) b.Password = "";
                return b;
            }
            catch (ArgumentException) { return null; }   // kata kunci tidak dikenal Npgsql
        }
        if (!teks.StartsWith("postgres://") && !teks.StartsWith("postgresql://")) return null;
        if (!Uri.TryCreate(teks, UriKind.Absolute, out var uri) || uri.Host.Length == 0) return null;

        var info = uri.UserInfo.Split(':', 2);
        var password = info.Length > 1 ? Uri.UnescapeDataString(info[1]) : "";
        var database = Uri.UnescapeDataString(uri.AbsolutePath.Trim('/'));
        return new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = database.Length > 0 ? database : "postgres",
            Username = Uri.UnescapeDataString(info[0]),
            Password = password.StartsWith("[") ? "" : password
        };
    }

    // Buat database (jika belum ada) lalu tabel + seed. Melempar exception kalau gagal.
    public static void EnsureDatabase(string connectionString)
    {
        var target = new NpgsqlConnectionStringBuilder(connectionString);
        var databaseName = target.Database ?? "swasana_db";

        var admin = new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres", Pooling = false };
        using (var conn = new NpgsqlConnection(admin.ConnectionString))
        {
            conn.Open();
            using var check = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @name", conn);
            check.Parameters.AddWithValue("name", databaseName);
            if (check.ExecuteScalar() == null)
            {
                // Nama database tidak bisa dikirim sebagai parameter, jadi di-quote manual
                using var create = new NpgsqlCommand($"CREATE DATABASE \"{databaseName.Replace("\"", "\"\"")}\"", conn);
                create.ExecuteNonQuery();
            }
        }

        EnsureSchema(connectionString);
    }

    // Jalankan skema (tabel, kolom baru, seed). Aman diulang, dipanggil juga setiap aplikasi dibuka
    // supaya database dari versi lama otomatis mendapat kolom/tabel baru.
    public static void EnsureSchema(string connectionString)
    {
        try
        {
            using var db = new NpgsqlConnection(connectionString);
            db.Open();
            using var schema = new NpgsqlCommand(ReadSchema(), db);
            schema.ExecuteNonQuery();
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.InsufficientPrivilege)
        {
            // Akun berhak terbatas (misalnya swasana_app di Supabase) tidak boleh membuat tabel.
            // Itu tidak masalah selama tabel SWASANA sudah disiapkan oleh pemilik database.
            if (!SkemaLengkap(connectionString))
                throw new InvalidOperationException(
                    "Akun database ini tidak boleh membuat tabel, dan tabel SWASANA belum lengkap. " +
                    "Jalankan swasana_schema.sql dengan akun pemilik database (misalnya postgres) dulu, lalu sambungkan lagi.", ex);
        }
    }

    // Keenam tabel SWASANA dan kolom terbaru (is_favorite, password_hash) sudah ada dan bisa diakses akun ini
    public static bool SkemaLengkap(string connectionString)
    {
        using var db = new NpgsqlConnection(connectionString);
        db.Open();
        using var cek = new NpgsqlCommand("""
            SELECT (SELECT count(*) FROM information_schema.tables
                    WHERE table_schema = 'public'
                      AND table_name IN ('users','locations','risk_levels','recommendations','weather_data','search_history')) = 6
               AND EXISTS (SELECT 1 FROM information_schema.columns
                           WHERE table_schema = 'public' AND table_name = 'locations' AND column_name = 'is_favorite')
               AND EXISTS (SELECT 1 FROM information_schema.columns
                           WHERE table_schema = 'public' AND table_name = 'users' AND column_name = 'password_hash')
            """, db);
        return cek.ExecuteScalar() is true;
    }

    private static string ReadSchema() =>
        BacaResource("swasana_schema.sql") ?? throw new InvalidOperationException("swasana_schema.sql tidak ditemukan di dalam aplikasi.");

    private static string? BacaResource(string nama)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(nama);
        if (stream == null) return null;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
