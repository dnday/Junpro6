-- Saran tindakan per aturan risiko, diambil dari sumber resmi. Jalankan di Supabase SQL Editor (akun pemilik).
-- Aman dijalankan ulang: isi tabel recommendations diganti seluruhnya.
--
-- Sumber:
--   WHO   : World Health Organization, Radiation: The ultraviolet (UV) index (Q&A), dan Global Solar UV Index: A Practical Guide (2002)
--   NWS   : U.S. National Weather Service, Heat Safety (weather.gov/safety/heat)
--   EPA   : U.S. EPA AirNow, Air Quality Index (AQI) - cautionary statements
--   BNPB  : Badan Nasional Penanggulangan Bencana, imbauan kesiapsiagaan bencana hidrometeorologi basah
--   BMKG  : Peraturan BMKG No. 9 Tahun 2022 tentang Peringatan Dini Cuaca Ekstrem

ALTER TABLE recommendations ADD COLUMN IF NOT EXISTS rule_name VARCHAR(40);
ALTER TABLE recommendations ADD COLUMN IF NOT EXISTS source VARCHAR(20);

DELETE FROM recommendations;
INSERT INTO recommendations (risk_id, rule_name, category, action_text, source) VALUES
    -- Status Aman (semua aturan aman)
    (1, NULL, 'aktivitas', 'Cuaca aman untuk beraktivitas di luar. Tetap pantau prakiraan dan peringatan dini BMKG.', 'BMKG'),

    -- Curah hujan
    (2, 'Curah hujan', 'perlindungan diri', 'Jangan berteduh di bawah pohon besar atau di dekat papan reklame.', 'BNPB'),
    (2, 'Curah hujan', 'aktivitas', 'Bersihkan selokan dari sampah dan waspadai genangan di sekitar rumah.', 'BNPB'),
    (3, 'Curah hujan', 'perlindungan diri', 'Jika tinggal di daerah rawan banjir atau longsor dan hujan lebat tak kunjung reda, segera mengungsi ke tempat yang lebih aman.', 'BNPB'),
    (3, 'Curah hujan', 'aktivitas', 'Tunda perjalanan yang tidak mendesak sampai hujan reda.', 'BNPB'),

    -- Hujan + angin
    (3, 'Hujan + angin', 'perlindungan diri', 'Jauhi pohon besar, papan reklame, dan bangunan yang mudah roboh.', 'BNPB'),
    (3, 'Hujan + angin', 'aktivitas', 'Jika sedang berkendara, menepilah di tempat yang aman sampai angin reda.', 'BMKG'),

    -- Indeks UV (WHO: UV 8 ke atas)
    (2, 'Indeks UV', 'aktivitas', 'Hindari berada di luar ruangan pada siang hari, sekitar pukul 10.00 sampai 16.00.', 'WHO'),
    (2, 'Indeks UV', 'perlindungan diri', 'Berteduhlah, lalu kenakan baju lengan panjang, tabir surya, dan topi.', 'WHO'),
    (3, 'Indeks UV', 'aktivitas', 'Sebisa mungkin tetap di dalam ruangan pada siang hari, sekitar pukul 10.00 sampai 16.00.', 'WHO'),
    (3, 'Indeks UV', 'perlindungan diri', 'Jika harus keluar, berteduhlah dan kenakan baju lengan panjang, tabir surya, topi, serta kacamata hitam.', 'WHO'),

    -- Heat index (NWS: extreme caution / danger)
    (2, 'Heat index', 'kesehatan', 'Minum air putih lebih sering meski tidak haus. Hindari minuman beralkohol dan minuman yang terlalu manis.', 'NWS'),
    (2, 'Heat index', 'aktivitas', 'Kurangi aktivitas berat di luar ruangan dan sering beristirahat di tempat teduh.', 'NWS'),
    (3, 'Heat index', 'kesehatan', 'Tetaplah di ruangan yang sejuk atau ber-AC, dan minum air putih secara teratur.', 'NWS'),
    (3, 'Heat index', 'perlindungan diri', 'Kenakan pakaian tipis berwarna terang. Jangan tinggalkan siapa pun di dalam mobil yang tertutup.', 'NWS'),
    (3, 'Heat index', 'aktivitas', 'Tengok keluarga dan tetangga, terutama lansia dan anak-anak.', 'NWS'),

    -- Kualitas udara (EPA: 101-150 tidak sehat bagi kelompok sensitif, 151+ tidak sehat)
    (2, 'Kualitas udara', 'kesehatan', 'Penderita penyakit jantung atau paru, lansia, dan anak-anak sebaiknya mengurangi aktivitas berat dan lama di luar ruangan.', 'EPA'),
    (3, 'Kualitas udara', 'kesehatan', 'Penderita penyakit jantung atau paru, lansia, dan anak-anak sebaiknya tidak beraktivitas berat dan lama di luar ruangan.', 'EPA'),
    (3, 'Kualitas udara', 'aktivitas', 'Semua orang sebaiknya mengurangi aktivitas berat dan lama di luar ruangan.', 'EPA'),

    -- Peringatan dini BMKG
    (2, 'Peringatan BMKG', 'perlindungan diri', 'BMKG mengeluarkan peringatan dini cuaca untuk lokasi ini. Ikuti arahan BMKG dan BPBD setempat.', 'BMKG'),
    (3, 'Peringatan BMKG', 'perlindungan diri', 'BMKG mengeluarkan peringatan dini cuaca berat untuk lokasi ini. Hindari bepergian dan ikuti arahan BMKG dan BPBD setempat.', 'BMKG');

NOTIFY pgrst, 'reload schema';
