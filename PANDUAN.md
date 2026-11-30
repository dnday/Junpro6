# Panduan SWASANA

SWASANA (Sistem Waspada Suasana & Adaptasi Iklim) adalah aplikasi desktop untuk mengecek cuaca terkini lokasi mana pun lewat **Open-Meteo Web API**. Aplikasi menilai tingkat risikonya (**Aman / Waspada / Bahaya**), memberi saran tindakan, dan menyimpan riwayat pengecekan ke database online (**Supabase**).

## 1. Kebutuhan

| Komponen | Keterangan |
|---|---|
| Windows 10 (versi 2004+) / 11, 64-bit | .NET **tidak** perlu diinstal, sudah ikut di dalam `Swasana.exe` |
| Koneksi internet | Untuk data cuaca dan pencarian lokasi |

## 2. Instalasi

1. Ekstrak `SWASANA.zip` ke folder mana saja, misalnya `D:\SWASANA`.
2. Jalankan `Swasana.exe`, lalu masuk dengan username dan password (atau buat akun baru). Tidak perlu menyiapkan database.

> Jika muncul peringatan Windows SmartScreen, klik **More info → Run anyway** (aplikasi belum ditandatangani digital).

## 3. Database online (Supabase API)

SWASANA memakai database PostgreSQL online di Supabase dan mengaksesnya lewat **Supabase API**, bukan koneksi database langsung:

```
Aplikasi → Supabase Auth (login) + REST API → PostgreSQL (Row Level Security)
```

- Aplikasi hanya membawa *anon key* Supabase, yang memang dirancang publik. Password database tidak ada di aplikasi.
- Akun dibuat dan dicek oleh **Supabase Auth**. Password disimpan Supabase sebagai hash bcrypt.
- **Row Level Security** di database memastikan setiap pengguna hanya bisa membaca dan menambah datanya sendiri. Identitas diambil dari token login, bukan dari data yang dikirim aplikasi. Tanpa login, semua data tertutup.

### Menyiapkan proyek Supabase sendiri (untuk pengembang)

1. Buat project di [supabase.com](https://supabase.com) (paket gratis cukup).
2. Di **SQL Editor**, jalankan `database/swasana_schema.sql`, lalu `database/supabase_api.sql`.
3. Di **Authentication → Sign In / Providers → Email**, matikan **Confirm email** (aplikasi memakai username, bukan email sungguhan).
4. Salin **Project URL** dan **anon key** (Project Settings → API Keys) ke konstanta `SupabaseUrl` dan `SupabaseAnonKey` di `Swasana/Program.cs`, lalu build ulang.

### Lupa password (dilakukan admin)

Akun SWASANA tidak memakai email sungguhan (username disimpan sebagai `username@swasana.app`), jadi reset lewat email tidak tersedia. Tautan **Lupa password?** di halaman Masuk meminta pengguna menghubungi admin. Admin lalu memberi password sementara lewat **SQL Editor** Supabase:

```sql
UPDATE auth.users
SET encrypted_password = extensions.crypt('PasswordSementara123', extensions.gen_salt('bf'))
WHERE email = 'namauser@swasana.app';
```

Ganti `namauser` dengan username pengguna (huruf kecil) dan `PasswordSementara123` dengan password sementara (minimal 6 karakter). Riwayat dan lokasi favorit pengguna tetap utuh. Setelah masuk dengan password sementara, pengguna segera menggantinya lewat **Ganti password** di menu utama.

Skema SQL lengkap ada di `swasana_schema.sql` jika ingin dijalankan manual lewat pgAdmin.

## 4. Cara pakai

1. **Masuk**: ketik username (3–30 karakter: huruf, angka, titik, garis bawah, strip) dan password lalu **Masuk**. Kalau username belum terdaftar atau password salah, muncul pertanyaan untuk membuat akun baru (pilih **Tidak** kalau hanya salah ketik); password akun baru minimal 6 karakter. Setiap akun hanya bisa melihat riwayatnya sendiri. Password bisa diganti lewat **Ganti password** di menu utama.
2. **Menu**: pilih **Cek cuaca**, **Riwayat**, **Gempa terkini**, **Tentang**, **Ganti password**, atau **Keluar**.
   - **Gempa terkini** menampilkan gempa terbaru (termasuk potensi tsunami dan daerah yang merasakan) serta 15 gempa M5+ terakhir dari BMKG.
   - Selama menu utama terbuka, SWASANA memeriksa lokasi favorit dan gempa BMKG sesaat setelah masuk lalu tiap 15 menit. Notifikasi Windows muncul kalau status favorit berubah menjadi Waspada/Bahaya atau ada gempa M5+ baru.
3. **Cek cuaca**:
   - Lokasi yang terakhir Anda cek langsung ditampilkan cuacanya saat halaman dibuka (tidak ditambahkan lagi ke riwayat sampai Anda menekan **Cek cuaca**).
   - Lokasi **favorit** tampil sebagai tombol di bawah kotak lokasi: klik sekali untuk langsung mengecek cuacanya. Tekan **☆** untuk menyimpan lokasi yang sedang dipilih (berubah menjadi ★), tekan lagi untuk menghapusnya. Favorit juga bisa dihapus dengan klik kanan atau tombol **Delete** saat tombolnya terpilih.
   - Mulai ketik nama kota, misalnya `yog`. Daftar saran muncul (lokasi Indonesia di atas). Pilih dengan klik, atau dengan panah ↑/↓ lalu Enter, dan cuacanya langsung tampil.
   - Atau klik **Lokasi saya** untuk memakai lokasi perangkat (layanan lokasi Windows harus aktif: *Settings › Privacy & security › Location*).
   - Bisa juga mengisi latitude/longitude sendiri (koma atau titik sama-sama diterima) lalu klik **Cek cuaca**.
   - Hasilnya:
     - panel cuaca dengan suhu, kondisi, dan suhu yang terasa, dengan latar dan animasi yang menyesuaikan cuaca;
     - prakiraan **per jam** (8 jam) atau **7 hari** (suhu maks/min dan peluang hujan), pilih dengan tombol di pojok panel prakiraan;
     - kelembapan, angin, curah hujan, indeks UV, dan kualitas udara (US AQI);
     - **status risiko** beserta alasannya;
     - kartu **saran tindakan**.
   - Setiap hasil otomatis tersimpan ke riwayat.
4. **Riwayat**: grafik **tren suhu maksimum & minimum harian** dari data yang tersimpan, lalu daftar semua pengecekan milik user yang sedang masuk, terbaru di atas. Ketik nama lokasi untuk menyaring langsung (atau tekan **Cari**), dan pilih status risiko di daftar di sebelahnya. Klik judul kolom untuk mengurutkan, arahkan kursor ke grafik untuk melihat suhu maks/min tiap hari, dan klik **Ekspor CSV** untuk menyimpan daftar yang sedang tampil ke file. Jendela ini bisa diperbesar.

### Aturan risiko

Status akhir = tingkat tertinggi dari enam aturan berikut. Ambangnya diambil dari peraturan BMKG, pedoman resmi, dan jurnal. Kartu status menampilkan satu chip per aturan (✓ berarti aman) dan rincian aturan yang memicu.

| Aturan | Waspada | Bahaya | Rujukan |
|---|---|---|---|
| Curah hujan | hujan lebat, 10 sampai di bawah 20 mm/jam | hujan sangat lebat, mulai 20 mm/jam | [1], [2] |
| Hujan dan angin | – | hujan mulai 10 mm/jam dan angin di atas 45 km/jam (25 knot) | [1] |
| Indeks UV | sangat tinggi, 8–10 | ekstrem, mulai 11 | [3], [4] |
| Heat index (dari suhu dan kelembapan) | *extreme caution*, 32–41 °C | *danger*, mulai 41 °C | [5], [6] |
| Kualitas udara (US AQI) | tidak sehat bagi kelompok sensitif, 101–150 | tidak sehat, mulai 151 | [7], [8] |
| Peringatan dini BMKG (khusus Indonesia) | ada peringatan aktif di lokasi | peringatan berkeparahan *Severe* atau *Extreme* | [9], [10] |

Aturan suhu udara saja (di atas 33/35 °C) dihapus karena ambang itu tidak ada di peraturan BMKG maupun jurnal; BMKG mendefinisikan suhu ekstrem sebagai penyimpangan dari normal setempat. Penilaian panas memakai heat index, yang menggabungkan suhu dan kelembapan. Peringatan dini BMKG diambil dari feed resmi BMKG (format CAP): aplikasi mengecek apakah koordinat lokasi berada di dalam polygon wilayah peringatan yang masih berlaku.

**Rujukan**

1. Badan Meteorologi, Klimatologi, dan Geofisika. (2010). *Peraturan Kepala BMKG Nomor Kep.009 Tahun 2010 tentang Prosedur Standar Operasional Pelaksanaan Peringatan Dini, Pelaporan, dan Diseminasi Informasi Cuaca Ekstrem* (Berita Negara RI 2010 No. 497). Kriteria cuaca ekstrem: hujan lebat mulai 20 mm/jam, angin kencang di atas 25 knot (45 km/jam). Kini digantikan Peraturan BMKG Nomor 9 Tahun 2022.
2. Lestari, T. A., dkk. Analisis hujan sangat lebat yang menyebabkan genangan di sebagian wilayah Jakarta menggunakan citra radar (studi kasus 18 Januari 2022). *Universitas Negeri Jakarta*. https://journal.unj.ac.id/unj/index.php/castle/article/view/67087 (kategori intensitas hujan BMKG; lebih dari 20 mm/jam tergolong sangat lebat).
3. World Health Organization. (2002). *Global Solar UV Index: A Practical Guide*. WHO, WMO, UNEP, ICNIRP.
4. Fioletov, V., Kerr, J. B., & Fergusson, A. (2010). The UV Index: definition, distribution and factors affecting it. *Canadian Journal of Public Health, 101*(4), I5–I9. https://doi.org/10.1007/BF03405303
5. Rothfusz, L. P. (1990). *The Heat Index "Equation"* (NWS Technical Attachment SR 90-23). National Weather Service.
6. Anderson, G. B., Bell, M. L., & Peng, R. D. (2013). Methods to calculate the heat index as an exposure metric in environmental health research. *Environmental Health Perspectives, 121*(10), 1111–1119. https://doi.org/10.1289/ehp.1206273
7. U.S. Environmental Protection Agency. (2018). *Technical Assistance Document for the Reporting of Daily Air Quality – the Air Quality Index (AQI)* (EPA-454/B-18-007).
8. Plaia, A., & Ruggieri, M. (2011). Air quality indices: a review. *Reviews in Environmental Science and Bio/Technology, 10*(2), 165–179. https://doi.org/10.1007/s11157-010-9227-2
9. Badan Meteorologi, Klimatologi, dan Geofisika. (2022). *Peraturan BMKG Nomor 9 Tahun 2022 tentang Peringatan Dini Cuaca Ekstrem*. Data: https://www.bmkg.go.id/alerts/nowcast/id
10. OASIS. (2010). *Common Alerting Protocol Version 1.2*. OASIS Standard. http://docs.oasis-open.org/emergency/cap/v1.2/CAP-v1.2-os.html

### Animasi

Panel cuaca menampilkan adegan yang mengikuti kondisi cuaca. Contohnya, orang berpayung saat hujan, orang bertopi lebar dengan botol minum saat panas, berteduh di bawah payung saat sangat panas, kilat saat badai, daun beterbangan saat angin kencang, dan bintang di malam hari. Semua animasi otomatis mati kalau *Animation effects* di Windows dimatikan (*Settings › Accessibility › Visual effects*).

## 5. Masalah umum

| Pesan | Penyebab dan solusi |
|---|---|
| *Username sudah terdaftar dan password salah* | Username itu sudah dipakai. Masukkan password yang benar, atau pilih username lain. Kalau lupa password, lihat **Lupa password** di bagian 3. |
| *Database online tidak bisa dihubungi* | Tidak ada internet atau layanan Supabase sedang tidak bisa diakses. Periksa koneksi lalu coba lagi. |
| *Open-Meteo tidak bisa dihubungi* | Tidak ada internet atau koneksi diblokir. |
| *Akses lokasi ditolak* | Aktifkan *Location* dan *Let desktop apps access your location* di Settings Windows. |
| *Lokasi "..." tidak ditemukan* | Periksa ejaan, pilih dari daftar saran, atau isi koordinat manual. |

## 6. Privasi

Koordinat lokasi yang dicek dikirim ke Open-Meteo (data cuaca). Untuk tombol **Lokasi saya**, koordinat juga dikirim ke BigDataCloud untuk mencari nama tempatnya. Riwayat dan lokasi favorit disimpan di database Supabase proyek ini dan hanya bisa dibaca oleh akun yang membuatnya.

## 7. Kredit

- Data cuaca, kualitas udara & geocoding: [Open-Meteo](https://open-meteo.com) (CC BY 4.0)
- Nama tempat dari koordinat: [BigDataCloud](https://www.bigdatacloud.com) reverse geocoding (client API gratis)
- Ikon cuaca: [Meteocons](https://github.com/basmilius/meteocons) oleh Bas Milius (MIT)
- Animasi transisi: [FluentTransitions](https://github.com/awaescher/FluentTransitions) (MIT)
- Database online dan autentikasi: [Supabase](https://supabase.com)

## 8. Untuk pengembang

```
dotnet run --project Swasana          # jalankan dari source
dotnet test Swasana.Tests             # unit test
dotnet publish Swasana -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish/SWASANA
```
