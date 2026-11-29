using Swasana.Data;
using Swasana.Models;

namespace Swasana
{
    // Ganti password akun yang sedang masuk. Form kecil, dibuat di kode tanpa designer.
    public class FormGantiPassword : Form
    {
        private readonly DatabaseContext db;
        private readonly User user;
        private readonly TextBox tbLama = Kotak(), tbBaru = Kotak(), tbUlang = Kotak();
        private readonly Label lblPesan = new() { ForeColor = Tema.Galat, Font = Tema.HurufSedang, AutoSize = false, Size = new Size(300, 36) };
        private readonly Button btnSimpan = new()
        {
            Text = "Simpan", BackColor = Tema.Langit, ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
            Font = Tema.HurufTebal, Size = new Size(300, 36), Cursor = Cursors.Hand, Name = "btnSimpan"
        };

        public FormGantiPassword(DatabaseContext db, User user)
        {
            this.db = db;
            this.user = user;
            Text = "Ganti password";
            Icon = Tema.IkonAplikasi;
            BackColor = Tema.Kabut;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Font;

            var tata = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 16), AutoSize = true };
            tata.Controls.Add(Judul("Password lama"));
            tata.Controls.Add(tbLama);
            tata.Controls.Add(Judul($"Password baru (minimal {FormLogin.PasswordMinimal} karakter)"));
            tata.Controls.Add(tbBaru);
            tata.Controls.Add(Judul("Ulangi password baru"));
            tata.Controls.Add(tbUlang);
            tata.Controls.Add(lblPesan);
            tata.Controls.Add(btnSimpan);
            Controls.Add(tata);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tbLama.Name = "tbLama"; tbBaru.Name = "tbBaru"; tbUlang.Name = "tbUlang";

            btnSimpan.FlatAppearance.BorderSize = 0;
            btnSimpan.Click += Simpan;
            AcceptButton = btnSimpan;
            Animasi.Hover(btnSimpan, Tema.HoverUtama);
        }

        private static TextBox Kotak() => new() { UseSystemPasswordChar = true, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 11F), Width = 300, MaxLength = 100 };
        private static Label Judul(string teks) => new() { Text = teks, AutoSize = true, Font = Tema.HurufTebal, ForeColor = Tema.Tinta, Margin = new Padding(0, 8, 0, 2) };

        private async void Simpan(object? sender, EventArgs e)
        {
            if (tbBaru.Text.Length < FormLogin.PasswordMinimal) { Gagal($"Password baru minimal {FormLogin.PasswordMinimal} karakter.", tbBaru); return; }
            if (tbBaru.Text != tbUlang.Text) { Gagal("Ulangan password baru tidak sama.", tbUlang); return; }

            btnSimpan.Enabled = false;
            try
            {
                string lama = tbLama.Text, baru = tbBaru.Text;
                // Password lama dicek dengan login ulang ke Supabase Auth, lalu password diganti di sana
                try { await Task.Run(() => db.masuk(user.Username, lama)); }
                catch (DatabaseException ex) when (ex.Kode == "invalid_credentials") { Gagal("Password lama salah.", tbLama); return; }
                await Task.Run(() => db.gantiPassword(baru));
                MessageBox.Show(this, "Password berhasil diganti.", "Ganti password", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
            }
            catch (DatabaseException ex)
            {
                Gagal(ex.Kode == "same_password" ? "Password baru sama dengan password lama." : ex.Message, tbBaru);
            }
            finally
            {
                btnSimpan.Enabled = true;
            }
        }

        private void Gagal(string pesan, TextBox fokus)
        {
            lblPesan.Text = pesan;
            fokus.Focus();
            fokus.SelectAll();
        }
    }
}
