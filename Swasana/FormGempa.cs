using System.Drawing.Drawing2D;
using Swasana.Services;

namespace Swasana
{
    // Gempa terbaru dan 15 gempa M5+ terakhir dari BMKG. Form dibuat di kode tanpa designer,
    // dengan gaya yang sama seperti halaman lain (header, kartu putih, tabel, tombol Kembali).
    public class FormGempa : Form
    {
        private readonly Panel kartu = new() { BackColor = Color.White, Location = new Point(24, 80), Size = new Size(792, 250), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        private readonly Label lblMagnitudo = new() { Name = "lblMagnitudo", Location = new Point(20, 46), Size = new Size(110, 110), TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Bahnschrift SemiBold", 30F), ForeColor = Color.White, Text = "–" };
        private readonly Label lblKetMag = new() { Location = new Point(20, 160), Size = new Size(110, 20), TextAlign = ContentAlignment.MiddleCenter, Font = Tema.HurufKategori, ForeColor = Tema.Redup, Text = "Magnitudo" };
        private readonly Label lblWilayah = new() { Name = "lblWilayah", Location = new Point(150, 40), Size = new Size(380, 50), Font = Tema.HurufTebal, ForeColor = Tema.Tinta, Text = "Memuat data gempa BMKG..." };
        private readonly Label lblDetail = new() { Name = "lblDetail", Location = new Point(150, 92), Size = new Size(380, 72), Font = Tema.HurufSedang, ForeColor = Tema.Redup };
        private readonly Label lblPotensi = new() { Name = "lblPotensi", Location = new Point(150, 170), Size = new Size(380, 26), Font = Tema.HurufTebal, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 8, 0), AutoSize = false };
        private readonly Label lblDirasakan = new() { Location = new Point(150, 200), Size = new Size(380, 40), Font = Tema.HurufKecil, ForeColor = Tema.Redup };
        private readonly PictureBox picShakemap = new() { Location = new Point(552, 14), Size = new Size(222, 222), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Tema.Kabut, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        private readonly Label lblTanpaPeta = new() { Location = new Point(552, 14), Size = new Size(222, 222), TextAlign = ContentAlignment.MiddleCenter, BackColor = Tema.Kabut, ForeColor = Tema.Redup, Font = Tema.HurufKecil, Anchor = AnchorStyles.Top | AnchorStyles.Right, Text = "Peta guncangan hanya tersedia untuk gempa terbaru", Visible = false };
        private readonly DataGridView tabel = new() { Name = "dgvGempa" };
        private readonly Button btnKembali = new() { Name = "btnKembali", Text = "Kembali", Size = new Size(100, 32), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Tema.Langit, Font = Tema.HurufBesar, Cursor = Cursors.Hand, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
        private readonly Label lblJudulKartu = new() { Text = "GEMPA TERBARU", Font = Tema.HurufKategori, ForeColor = Tema.Redup, Location = new Point(20, 14), AutoSize = true };
        private Color warnaMag = Tema.Kosong;
        private Gempa? terbaru;
        private List<Gempa> daftar = new();
        private bool mengisiTabel;

        public FormGempa()
        {
            Text = "SWASANA - Gempa terkini";
            Icon = Tema.IkonAplikasi;
            BackColor = Tema.Kabut;
            ClientSize = new Size(840, 680);
            MinimumSize = new Size(760, 600);
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Font;
            Font = Tema.HurufSedang;

            var header = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = Tema.Langit };
            header.Controls.Add(new Label { Text = "Gempa terkini", Font = new Font("Bahnschrift SemiBold", 18F), ForeColor = Color.White, AutoSize = true, Location = new Point(22, 15) });
            header.Controls.Add(new Label { Text = "Data BMKG", Font = Tema.HurufSedang, ForeColor = Color.FromArgb(198, 224, 230), AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(740, 24) });

            kartu.Paint += (s, e) => { using var pena = new Pen(Tema.Garis); e.Graphics.DrawRectangle(pena, 0, 0, kartu.Width - 1, kartu.Height - 1); };
            lblMagnitudo.Paint += GambarLingkaran;
            kartu.Controls.Add(lblJudulKartu);
            kartu.Controls.AddRange(new Control[] { lblMagnitudo, lblKetMag, lblWilayah, lblDetail, lblPotensi, lblDirasakan, picShakemap, lblTanpaPeta });

            var judulTabel = new Label { Text = "15 gempa terakhir dengan magnitudo 5 ke atas (klik untuk melihat detail)", Font = Tema.HurufTebal, ForeColor = Tema.Tinta, AutoSize = true, Location = new Point(24, 344) };
            AturTabel();
            var sumber = new Label { Text = "Sumber: BMKG (data.bmkg.go.id)", Font = Tema.HurufKecil, ForeColor = Tema.Redup, AutoSize = true, Anchor = AnchorStyles.Bottom | AnchorStyles.Left, Location = new Point(24, 640) };
            btnKembali.Location = new Point(716, 632);
            btnKembali.FlatAppearance.BorderColor = Tema.Garis;
            btnKembali.Click += (s, e) => Close();
            CancelButton = btnKembali;
            Animasi.Hover(btnKembali, Tema.HoverSekunder);

            Controls.AddRange(new Control[] { header, kartu, judulTabel, tabel, sumber, btnKembali });
            Animasi.FadeIn(this);
            Shown += async (s, e) => await MuatAsync();
        }

        private void AturTabel()
        {
            tabel.Location = new Point(24, 372);
            tabel.Size = new Size(792, 250);
            tabel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            tabel.AllowUserToAddRows = tabel.AllowUserToDeleteRows = tabel.AllowUserToResizeRows = false;
            tabel.ReadOnly = true;
            tabel.RowHeadersVisible = false;
            tabel.MultiSelect = false;
            tabel.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            tabel.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            tabel.BackgroundColor = Color.White;
            tabel.BorderStyle = BorderStyle.FixedSingle;
            tabel.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            tabel.GridColor = Color.FromArgb(227, 235, 239);
            tabel.EnableHeadersVisualStyles = false;
            tabel.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            tabel.ColumnHeadersHeight = 34;
            tabel.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            tabel.RowTemplate.Height = 32;
            tabel.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(227, 235, 239), ForeColor = Tema.Tinta, Font = Tema.HurufTebal, Padding = new Padding(4, 0, 0, 0),
                SelectionBackColor = Color.FromArgb(227, 235, 239), SelectionForeColor = Tema.Tinta
            };
            tabel.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White, ForeColor = Tema.Tinta, Font = Tema.HurufBesar, Padding = new Padding(4, 0, 0, 0),
                SelectionBackColor = Tema.Terpilih, SelectionForeColor = Tema.Tinta
            };
            // Klik baris -> kartu di atas menampilkan gempa itu
            tabel.SelectionChanged += (s, e) =>
            {
                if (mengisiTabel || tabel.SelectedRows.Count != 1) return;
                var i = tabel.SelectedRows[0].Index;
                if (i < daftar.Count)
                    Tampilkan(daftar[i], terbaru != null && daftar[i].Waktu == terbaru.Waktu ? "GEMPA TERBARU" : "GEMPA DIPILIH");
            };
            tabel.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Waktu (WIB)", FillWeight = 22 });
            tabel.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "M", FillWeight = 7, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter, Font = Tema.HurufTebal } });
            tabel.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Kedalaman", FillWeight = 12 });
            tabel.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Wilayah", FillWeight = 37 });
            tabel.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Potensi", FillWeight = 22 });
        }

        // Warna lingkaran magnitudo: kuning di bawah 5, oranye 5-5,9, merah mulai 6
        public static Color WarnaMagnitudo(double m) =>
            m >= 6 ? Tema.Galat : m >= 5 ? Color.FromArgb(214, 120, 20) : Color.FromArgb(232, 163, 23);

        private void GambarLingkaran(object? sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var kuas = new SolidBrush(warnaMag);
            e.Graphics.FillEllipse(kuas, 2, 2, lblMagnitudo.Width - 5, lblMagnitudo.Height - 5);
            TextRenderer.DrawText(e.Graphics, lblMagnitudo.Text, lblMagnitudo.Font, lblMagnitudo.ClientRectangle, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        // Magnitudo ditulis dengan titik desimal (5.1) seperti di situs BMKG
        public static string Mag(double m) => m.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);

        private static string Wib(DateTimeOffset t) => t.ToOffset(TimeSpan.FromHours(7)).ToString("dd MMM yyyy, HH:mm");

        // Isi kartu atas dengan satu gempa. Peta guncangan dan "dirasakan" hanya tersedia untuk gempa terbaru.
        private void Tampilkan(Gempa g, string judul)
        {
            lblJudulKartu.Text = judul;
            warnaMag = WarnaMagnitudo(g.Magnitudo);
            lblMagnitudo.Text = Mag(g.Magnitudo);
            lblMagnitudo.Invalidate();
            lblWilayah.Text = g.Wilayah;
            lblDetail.Text = $"{Wib(g.Waktu)} WIB" + Environment.NewLine + $"Kedalaman {g.Kedalaman}";
            lblPotensi.Text = g.Potensi;
            lblPotensi.BackColor = g.BerpotensiTsunami ? Tema.Galat : Color.FromArgb(232, 245, 233);
            lblPotensi.ForeColor = g.BerpotensiTsunami ? Color.White : Color.FromArgb(46, 125, 50);
            var info = terbaru != null && g.Waktu == terbaru.Waktu ? terbaru : g;
            lblDirasakan.Text = info.Dirasakan is "" or "-" ? "" : "Dirasakan: " + info.Dirasakan;
            picShakemap.Image = null;
            picShakemap.Visible = info.UrlShakemap != null;
            lblTanpaPeta.Visible = info.UrlShakemap == null;
            if (info.UrlShakemap != null) picShakemap.LoadAsync(info.UrlShakemap);
        }

        private async Task MuatAsync()
        {
            try
            {
                var tugasTerbaru = GempaBmkg.TerbaruAsync();
                daftar = await GempaBmkg.TerkiniAsync();
                terbaru = await tugasTerbaru;
                Tampilkan(terbaru, "GEMPA TERBARU");

                mengisiTabel = true;
                foreach (var x in daftar)
                {
                    var i = tabel.Rows.Add(Wib(x.Waktu), Mag(x.Magnitudo), x.Kedalaman, x.Wilayah, x.Potensi);
                    tabel.Rows[i].Cells[1].Style.ForeColor = WarnaMagnitudo(x.Magnitudo);
                    if (x.BerpotensiTsunami) tabel.Rows[i].Cells[4].Style.ForeColor = Tema.Galat;
                }
                tabel.ClearSelection();
                mengisiTabel = false;
            }
            catch (Exception)
            {
                lblWilayah.Text = "Data gempa BMKG tidak bisa diambil.";
                lblDetail.Text = "Periksa koneksi internet, lalu buka halaman ini lagi.";
            }
        }
    }
}
