using Swasana.Data;
using Swasana.Models;
using Swasana.Services;

namespace Swasana
{
    public partial class FormLogin : Form
    {
        public DatabaseContext Db { get; private set; }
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

        private async void btnLogin_Click(object sender, EventArgs e)
        {
            var username = tbUsername.Text.Trim();
            if (username.Length == 0)
            {
                lblPesan.Text = "Isi username dulu untuk masuk.";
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
                var users = new UserRepository(Db);
                var ditemukan = await Task.Run(() => users.FindByUsername(username));
                if (ditemukan == null)
                {
                    putar.Dispose();
                    var jawaban = MessageBox.Show(this,
                        $"Username \"{username}\" belum terdaftar. Buat akun baru dengan username ini?",
                        "Akun baru", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (jawaban != DialogResult.Yes)
                    {
                        tbUsername.Focus();
                        tbUsername.SelectAll();
                        return;
                    }
                    if (!PasswordCukup(password)) return;
                    ditemukan = await Task.Run(() => users.Insert(new User { Username = username, PasswordHash = Sandi.Hash(password) }));
                }
                else if (ditemukan.PasswordHash == null)
                {
                    // Akun lama dari sebelum ada password: password yang diketik sekarang menjadi passwordnya
                    if (!PasswordCukup(password)) return;
                    var akun = ditemukan;
                    await Task.Run(() => users.SetPassword(akun.UserId, Sandi.Hash(password)));
                }
                else if (!await Task.Run(() => Sandi.Cocok(password, ditemukan.PasswordHash)))
                {
                    lblPesan.Text = "Username atau password salah.";
                    tbPassword.Focus();
                    tbPassword.SelectAll();
                    return;
                }
                User = ditemukan;
                DialogResult = DialogResult.OK;
            }
            catch (Exception)
            {
                lblPesan.Text = "Database tidak bisa diakses. Periksa lewat \"Atur koneksi database\".";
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
            if (password.Length >= Sandi.PanjangMinimal) return true;
            lblPesan.Text = $"Password minimal {Sandi.PanjangMinimal} karakter.";
            tbPassword.Focus();
            return false;
        }

        private void lnkPengaturan_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            using var setup = new FormKoneksi();
            if (setup.ShowDialog(this) == DialogResult.OK)
            {
                Db = new DatabaseContext(setup.ConnectionString);
                lblPesan.Text = "";
            }
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
        }
    }
}
