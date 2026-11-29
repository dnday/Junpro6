using Swasana.Services;

namespace Swasana
{
    // Gempa terbaru dan 15 gempa M5+ terakhir dari BMKG. Form dibuat di kode tanpa designer.
    public class FormGempa : Form
    {
        private readonly Label lblTerbaru = new() { Dock = DockStyle.Top, Height = 96, Padding = new Padding(16, 12, 16, 8), Font = Tema.HurufBesar, ForeColor = Color.White, BackColor = Tema.Langit, Name = "lblTerbaru", Text = "Memuat data gempa BMKG..." };
        private readonly ListView lv = new() { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, Font = Tema.HurufSedang, BorderStyle = BorderStyle.None, Name = "lvGempa" };

        public FormGempa()
        {
            Text = "Gempa terkini (BMKG)";
            Icon = Tema.IkonAplikasi;
            BackColor = Tema.Kabut;
            ClientSize = new Size(760, 460);
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;

            lv.Columns.Add("Waktu (WIB)", 130);
            lv.Columns.Add("M", 45, HorizontalAlignment.Center);
            lv.Columns.Add("Kedalaman", 80);
            lv.Columns.Add("Wilayah", 260);
            lv.Columns.Add("Potensi", 225);
            var judul = new Label { Dock = DockStyle.Top, Height = 30, Padding = new Padding(12, 8, 0, 0), Font = Tema.HurufTebal, ForeColor = Tema.Tinta, Text = "15 gempa terakhir dengan magnitudo 5 ke atas" };
            var sumber = new Label { Dock = DockStyle.Bottom, Height = 24, Padding = new Padding(12, 4, 0, 0), Font = Tema.HurufKecil, ForeColor = Tema.Redup, Text = "Sumber: BMKG (data.bmkg.go.id)" };
            Controls.Add(lv);
            Controls.Add(judul);
            Controls.Add(sumber);
            Controls.Add(lblTerbaru);
            Animasi.FadeIn(this);
            Shown += async (s, e) => await MuatAsync();
        }

        private static string Wib(DateTimeOffset t) => t.ToOffset(TimeSpan.FromHours(7)).ToString("dd MMM yyyy HH:mm");

        private async Task MuatAsync()
        {
            try
            {
                var terbaru = GempaBmkg.TerbaruAsync();
                var daftar = await GempaBmkg.TerkiniAsync();
                var g = await terbaru;
                lblTerbaru.Text = $"Gempa terbaru  M {g.Magnitudo:0.0}  ·  {Wib(g.Waktu)} WIB  ·  kedalaman {g.Kedalaman}\n{g.Wilayah}\n{g.Potensi}" +
                                  (g.Dirasakan is "" or "-" ? "" : $"  ·  Dirasakan: {g.Dirasakan}");
                if (g.Potensi.Contains("berpotensi tsunami", StringComparison.OrdinalIgnoreCase) && !g.Potensi.StartsWith("Tidak", StringComparison.OrdinalIgnoreCase))
                    lblTerbaru.BackColor = Tema.Galat;
                foreach (var x in daftar)
                    lv.Items.Add(new ListViewItem(new[] { Wib(x.Waktu), x.Magnitudo.ToString("0.0"), x.Kedalaman, x.Wilayah, x.Potensi }));
            }
            catch (Exception)
            {
                lblTerbaru.Text = "Data gempa BMKG tidak bisa diambil. Periksa koneksi internet lalu buka lagi.";
                lblTerbaru.BackColor = Tema.Galat;
            }
        }
    }
}
