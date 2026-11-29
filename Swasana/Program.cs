using Swasana.Data;

namespace Swasana;

static class Program
{
    // Proyek Supabase SWASANA. Anon key memang dirancang publik: tanpa login, RLS menolak semua akses data.
    private const string SupabaseUrl = "https://kwwzinpyinrvduqxbrbq.supabase.co";
    private const string SupabaseAnonKey = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6Imt3d3ppbnB5aW5ydmR1cXhicmJxIiwicm9sZSI6ImFub24iLCJpYXQiOjE3OTUzNTMyMjQsImV4cCI6MjExMDkyOTIyNH0.grKqISlDtJU8B6UY4ate7pi_qNyXrD0L0_WyVYYKJek";

    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        var db = new DatabaseContext(SupabaseUrl, SupabaseAnonKey);
        using var login = new FormLogin(db);
        if (login.ShowDialog() != DialogResult.OK || login.User == null) return;

        Application.Run(new FormUtama(login.Db, login.User));
    }
}
