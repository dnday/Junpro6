using Swasana.Data;
using Swasana.Models;
using Swasana.Services;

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
            tata.Controls.Add(Judul($"Password baru (minimal {Sandi.PanjangMinimal} karakter)"));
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
            if (user.PasswordHash != null && !Sandi.Cocok(tbLama.Text, user.PasswordHash)) { Gagal("Password lama salah.", tbLama); return; }
            if (tbBaru.Text.Length < Sandi.PanjangMinimal) { Gagal($"Password baru minimal {Sandi.PanjangMinimal} karakter.", tbBaru); return; }
            if (tbBaru.Text != tbUlang.Text) { Gagal("Ulangan password baru tidak sama.", tbUlang); return; }

            btnSimpan.Enabled = false;
            try
            {
                var hash = Sandi.Hash(tbBaru.Text);
                await Task.Run(() => new UserRepository(db).SetPassword(user.UserId, hash));
                user.PasswordHash = hash;
                MessageBox.Show(this, "Password berhasil diganti.", "Ganti password", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
            }
            catch (Exception)
            {
                Gagal("Database tidak bisa diakses. Coba lagi nanti.", tbBaru);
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
