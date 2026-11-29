using Swasana.Data;
using Swasana.Models;

namespace Swasana
{
    public partial class FormLogin : Form
    {
        public DatabaseContext Db { get; }
        public User? User { get; private set; }

        public FormLogin(DatabaseContext db)
        {
            InitializeComponent();
            Icon = Tema.IkonAplikasi;
            Db = db;
            picLogo.Image = Ikon.Muat("partly-cloudy-day");
            Animasi.IkonHidup(picLogo, this, "partly-cloudy-day");
            Animasi.FadeIn(this);
            Animasi.Hover(btnLogin, Tema.HoverUtama);
            Animasi.Hover(btnClose, Tema.HoverSekunder);
        }

        public const int PasswordMinimal = 6;

        // Username menjadi bagian email akun Supabase, jadi dibatasi huruf kecil, angka, titik, garis bawah, strip
        public static bool UsernameValid(string username) =>
            System.Text.RegularExpressions.Regex.IsMatch(username, "^[a-z0-9._-]{3,30}$");

        private async void btnLogin_Click(object sender, EventArgs e)
        {
            var username = tbUsername.Text.Trim().ToLowerInvariant();
            if (!UsernameValid(username))
            {
                lblPesan.Text = "Username 3-30 karakter: huruf, angka, titik, garis bawah, atau strip.";
                tbUsername.Focus();
                return;
            }
            var password = tbPassword.Text;
            if (password.Length == 0)
            {
                lblPesan.Text = "Isi password dulu untuk masuk.";
                tbPassword.Focus();
                return;
            }

            lblPesan.Text = "";
            Cursor = Cursors.WaitCursor;
            btnLogin.Enabled = false;
            var putar = Animasi.Spinner(btnLogin, "Memeriksa");
            try
            {
                try
                {
                    await Task.Run(() => Db.masuk(username, password));
                }
                catch (DatabaseException ex) when (ex.Kode == "invalid_credentials")
                {
                    // Supabase tidak membedakan "akun belum ada" dan "password salah" (mencegah tebak username)
                    putar.Dispose();
                    var jawaban = MessageBox.Show(this,
                        $"Username \"{username}\" belum terdaftar, atau passwordnya salah.\n\nBuat akun baru dengan username dan password ini?",
                        "Masuk", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (jawaban != DialogResult.Yes)
                    {
                        tbPassword.Focus();
                        tbPassword.SelectAll();
                        return;
                    }
                    if (!PasswordCukup(password)) return;
                    try { await Task.Run(() => Db.daftar(username, password)); }
                    catch (DatabaseException dx) when (dx.Kode == "user_already_exists")
                    {
                        lblPesan.Text = "Username sudah terdaftar dan password salah.";
                        tbPassword.Focus();
                        tbPassword.SelectAll();
                        return;
                    }
                }

                var users = new UserRepository(Db);
                User = await Task.Run(() => users.GetMilikSaya() ?? users.Insert(new User { Username = username }));
                DialogResult = DialogResult.OK;
            }
            catch (DatabaseException ex) when (ex.Kode == "23505")
            {
                lblPesan.Text = "Username ini sudah dipakai akun versi lama. Pilih username lain.";
            }
            catch (DatabaseException ex) when (ex.Kode == "weak_password")
            {
                lblPesan.Text = $"Password minimal {PasswordMinimal} karakter.";
            }
            catch (DatabaseException ex)
            {
                lblPesan.Text = ex.Message;
            }
            catch (Exception)
            {
                lblPesan.Text = "Database online tidak bisa diakses. Coba lagi nanti.";
            }
            finally
            {
                putar.Dispose();
                Cursor = Cursors.Default;
                btnLogin.Enabled = true;
            }
        }

        private bool PasswordCukup(string password)
        {
            if (password.Length >= PasswordMinimal) return true;
            lblPesan.Text = $"Password minimal {PasswordMinimal} karakter.";
            tbPassword.Focus();
            return false;
        }

        // Lupa password direset oleh admin lewat Supabase (lihat PANDUAN.md), karena akun tidak memakai email sungguhan
        private void lnkLupa_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            MessageBox.Show(this,
                "Hubungi admin SWASANA dan sebutkan username Anda.\n\n" +
                "Admin akan mengatur password sementara. Setelah masuk dengan password itu, " +
                "segera ganti lewat menu Ganti password di menu utama.",
                "Lupa password", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
        }
    }
}
