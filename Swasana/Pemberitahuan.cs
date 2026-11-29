using Swasana.Data;
using Swasana.Models;
using Swasana.Services;

namespace Swasana
{
    // Notifikasi Windows selama aplikasi terbuka: status lokasi favorit naik ke Waspada/Bahaya,
    // dan gempa M5+ baru dari BMKG. Diperiksa sesaat setelah masuk, lalu tiap 15 menit.
    public sealed class Pemberitahuan : IDisposable
    {
        private readonly DatabaseContext db;
        private readonly User user;
        private readonly NotifyIcon ikon = new() { Icon = Tema.IkonAplikasi, Text = "SWASANA", Visible = true };
        private readonly System.Windows.Forms.Timer timer = new() { Interval = 5000 };
        private readonly Dictionary<int, RiskLevel> statusTerakhir = new();
        private readonly WeatherService cuaca = new();
        private readonly RiskEvaluator penilai = new();
        private DateTimeOffset gempaTerakhir = DateTimeOffset.Now.AddHours(-1);   // saat baru masuk, gempa 1 jam terakhir ikut diberitahukan
        private bool sibuk;

        public Pemberitahuan(DatabaseContext db, User user)
        {
            this.db = db;
            this.user = user;
            timer.Tick += async (s, e) => { timer.Interval = 15 * 60 * 1000; await PeriksaAsync(); };
            timer.Start();
        }

        // Beri tahu kalau status tidak aman dan berbeda dari pemeriksaan sebelumnya
        public static bool StatusPerluDiberitahu(RiskLevel? sebelum, RiskLevel sekarang) =>
            sekarang != RiskLevel.Aman && sekarang != sebelum;

        public static bool GempaPerluDiberitahu(Gempa g, DateTimeOffset terakhirDilihat) =>
            g.Magnitudo >= 5 && g.Waktu > terakhirDilihat;

        private async Task PeriksaAsync()
        {
            if (sibuk) return;
            sibuk = true;
            try
            {
                var pesan = new List<string>();
                List<Location> favorit;
                try { favorit = await Task.Run(() => new LocationRepository(db).GetFavorites(user.UserId)); }
                catch (Exception) { favorit = new(); }

                foreach (var lokasi in favorit)
                {
                    try
                    {
                        var data = await cuaca.GetCurrentAsync(lokasi.Latitude, lokasi.Longitude);
                        var level = penilai.evaluateRisk(data);
                        RiskLevel? lama = statusTerakhir.TryGetValue(lokasi.LocationId, out var l) ? l : null;
                        if (StatusPerluDiberitahu(lama, level))
                        {
                            var pemicu = penilai.rincian(data).Where(r => r.Level == level).Select(r => r.Nama);
                            pesan.Add($"{lokasi.Name}: {level} ({string.Join(", ", pemicu)})");
                        }
                        statusTerakhir[lokasi.LocationId] = level;
                    }
                    catch (Exception) { }   // satu lokasi gagal tidak menghentikan yang lain
                }

                try
                {
                    var g = await GempaBmkg.TerbaruAsync();
                    if (GempaPerluDiberitahu(g, gempaTerakhir))
                    {
                        pesan.Add($"Gempa M {FormGempa.Mag(g.Magnitudo)}, {g.Wilayah}. {g.Potensi}");
                        gempaTerakhir = g.Waktu;
                    }
                }
                catch (Exception) { }

                if (pesan.Count > 0)
                {
                    var isi = string.Join("\n", pesan);
                    ikon.ShowBalloonTip(10000, "SWASANA - Waspada", isi.Length > 250 ? isi[..247] + "..." : isi, ToolTipIcon.Warning);
                }
            }
            finally
            {
                sibuk = false;
            }
        }

        public void Dispose()
        {
            timer.Dispose();
            ikon.Visible = false;
            ikon.Dispose();
        }
    }
}
