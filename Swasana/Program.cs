using Swasana.Data;

namespace Swasana;

static class Program
{
    // Proyek Supabase SWASANA. Anon key memang dirancang publik: tanpa login, RLS menolak semua akses data.
    private const string SupabaseUrl = "https://kwwzinpyinrvduqxbrbq.supabase.co";
    private const string SupabaseAnonKey = "ISI_ANON_KEY";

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
