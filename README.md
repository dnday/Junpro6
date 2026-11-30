# SWASANA

**Sistem Waspada Suasana & Adaptasi Iklim**: aplikasi desktop Windows untuk mengecek cuaca terkini, menilai tingkat risikonya (**Aman / Waspada / Bahaya**), dan memberi saran tindakan yang bisa langsung dilakukan.

**Kelompok 6** · Project Senior Project TI (Junior Project)  
Departemen Teknik Elektro dan Teknologi Informasi, Fakultas Teknik, Universitas Gadjah Mada.

**[Unduh versi terbaru](https://github.com/dnday/Junpro6/releases/latest)**: ekstrak `SWASANA.zip`, jalankan `Swasana.exe`, lalu masuk dengan username dan password (atau buat akun baru). Data tersimpan di database online lewat Supabase API. Tidak perlu menginstal .NET.

![Cek cuaca](docs/pengujian/T11-hasil-sleman.png)

**[▶ Tonton video demo (±2 menit)](https://dnday.github.io/Junpro6/demo/SWASANA-demo.mp4)**: masuk, saran lokasi, status risiko, peringatan dini BMKG, favorit, prakiraan 7 hari, dan riwayat.

## Daftar isi
- [Latar belakang](#latar-belakang)
- [Fitur](#fitur)
- [Tampilan](#tampilan)
- [Cara pakai](#cara-pakai)
- [Aturan risiko](#aturan-risiko)
- [Aplikasi sejenis](#aplikasi-sejenis)
- [Rancangan sistem](#rancangan-sistem)
- [Basis data](#basis-data)
- [Class diagram](#class-diagram)
- [Pengujian](#pengujian)
- [Teknologi](#teknologi)
- [Tim](#tim)
- [Kredit](#kredit)
- [Lisensi](#lisensi)

## Latar belakang

Aplikasi cuaca pada umumnya hanya menampilkan angka mentah (suhu, kelembapan, curah hujan) tanpa menjelaskan seberapa berbahaya kondisinya. SWASANA mengubah data cuaca dari Open-Meteo menjadi status risiko yang mudah dipahami, lengkap dengan alasan dan saran tindakan, serta menyimpan riwayat pengecekan untuk melihat tren.

## Fitur

| Fitur | Keterangan |
|---|---|
| Cek cuaca terkini | Suhu, suhu yang terasa, kelembapan, angin, curah hujan, indeks UV, dan kualitas udara (AQI) |
| Pencarian lokasi | Saran lokasi muncul saat mengetik (misalnya "yog" menjadi DI Yogyakarta), lokasi Indonesia didahulukan |
| Lokasi saya | Memakai layanan lokasi Windows, lalu nama tempatnya dicari otomatis |
| Lokasi favorit | Simpan lokasi dengan tombol ☆, cek cuacanya sekali klik |
| Prakiraan | Per jam (8 jam) dan 7 hari ke depan |
| Status risiko | Aman / Waspada / Bahaya dari 6 aturan berbasis BMKG, WHO, NOAA, dan US EPA, termasuk peringatan dini resmi BMKG, ditampilkan beserta nilai yang dinilai |
| Gempa terkini | Gempa terbaru dan 15 gempa M5+ terakhir dari data terbuka BMKG |
| Notifikasi Windows | Selama aplikasi terbuka, lokasi favorit dan gempa BMKG diperiksa tiap 15 menit; muncul notifikasi kalau status favorit menjadi Waspada/Bahaya atau ada gempa M5+ baru |
| Akun | Login dengan password lewat Supabase Auth dan menu ganti password; data tiap akun dilindungi Row Level Security |
| Saran tindakan | Kartu saran per kategori (aktivitas, kesehatan, perlindungan diri) |
| Riwayat | Semua pengecekan tersimpan, bisa dicari per lokasi dan disaring per status, dengan grafik tren suhu harian dan ekspor ke CSV |
| Database | PostgreSQL online di Supabase, diakses lewat Supabase API (REST + Auth); tabel dibuat dengan skrip di folder `database` |
| Tampilan | Ikon cuaca, latar langit sesuai cuaca, adegan animasi (hujan, panas, badai, angin, malam), kartu risiko berputar 3D |
| Aksesibilitas | Kontras teks memenuhi WCAG AA, status tidak hanya ditandai warna, animasi mati jika efek animasi Windows dimatikan |

## Tampilan

| Masuk | Menu |
|---|---|
| ![Masuk](docs/pengujian/T05a-login.png) | ![Menu](docs/pengujian/T05-menu-utama.png) |

**Saran lokasi saat mengetik**

![Saran lokasi](docs/pengujian/T10-saran-lokasi.png)

**Lokasi favorit dan prakiraan 7 hari**

![Prakiraan 7 hari](docs/pengujian/T21-prakiraan-7-hari.png)

**Status berbeda menyesuaikan kondisi**

![Ho Chi Minh](docs/pengujian/T13-hasil-ho-chi-minh.png)

![Alice Springs](docs/pengujian/T14-hasil-alice-springs.png)

**Peringatan dini resmi BMKG ikut dinilai (lokasi di Indonesia)**

![Peringatan BMKG](docs/pengujian/T23-peringatan-bmkg.png)

**Riwayat dan grafik tren suhu harian**

![Riwayat](docs/pengujian/T16-riwayat-dan-tren.png)

## Cara pakai

1. Unduh `SWASANA.zip` dari halaman [rilis](https://github.com/dnday/Junpro6/releases/latest) dan ekstrak ke folder mana saja.
2. Jalankan `Swasana.exe`. Jika muncul peringatan SmartScreen, pilih **More info → Run anyway**.
3. Ketik username dan password lalu **Masuk**. Username baru dikonfirmasi dulu sebelum didaftarkan; password minimal 6 karakter dan dikelola Supabase Auth.
4. Pilih **Cek cuaca**, ketik nama kota lalu pilih dari daftar saran, atau tekan **Lokasi saya**.
5. Tekan **☆** untuk menyimpan lokasi favorit, dan buka **Riwayat** untuk melihat tren.

Kebutuhan: Windows 10 (versi 2004+) / 11 64-bit dan koneksi internet. Panduan lengkap, termasuk menyiapkan proyek Supabase sendiri, ada di [PANDUAN.md](https://github.com/dnday/Junpro6/blob/main/PANDUAN.md).

## Aturan risiko

Status akhir adalah tingkat tertinggi dari enam aturan. Setiap aturan adalah class turunan dari `RiskRule` (inheritance) yang mengisi method `Evaluate()` dengan caranya sendiri (polymorphism). Ambang tiap aturan diambil dari peraturan BMKG, pedoman resmi, dan jurnal.

| Aturan | Waspada | Bahaya | Rujukan |
|---|---|---|---|
| Curah hujan | hujan lebat, 10 sampai di bawah 20 mm/jam | hujan sangat lebat, mulai 20 mm/jam | [1], [2] |
| Hujan dan angin | – | hujan mulai 10 mm/jam dan angin di atas 45 km/jam (25 knot) | [1] |
| Indeks UV | sangat tinggi, 8–10 | ekstrem, mulai 11 | [3], [4] |
| Heat index (dari suhu dan kelembapan) | *extreme caution*, 32–41 °C | *danger*, mulai 41 °C | [5], [6] |
| Kualitas udara (US AQI) | tidak sehat bagi kelompok sensitif, 101–150 | tidak sehat, mulai 151 | [7], [8] |
| Peringatan dini BMKG (khusus Indonesia) | ada peringatan aktif di lokasi | peringatan berkeparahan *Severe* atau *Extreme* | [9], [10] |

Aturan suhu udara saja (di atas 33/35 °C) dihapus karena ambang itu tidak ada di peraturan BMKG maupun jurnal; BMKG mendefinisikan suhu ekstrem sebagai penyimpangan dari normal setempat. Penilaian panas memakai heat index, yang menggabungkan suhu dan kelembapan. Peringatan dini BMKG diambil dari feed resmi BMKG (format CAP): aplikasi mengecek apakah koordinat lokasi berada di dalam polygon wilayah peringatan yang masih berlaku.

### Rujukan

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

### Saran tindakan

Saran ditampilkan untuk setiap aturan yang terpicu, sesuai level aturan itu sendiri, dan setiap kartu mencantumkan sumbernya. Isinya ada di `database/saran_resmi.sql`.

| Aturan | Sumber saran |
|---|---|
| Curah hujan, hujan dan angin | BNPB: imbauan kesiapsiagaan bencana hidrometeorologi basah (jauhi pohon besar dan papan reklame, bersihkan saluran air, mengungsi bila hujan lebat berlangsung lama di daerah rawan) |
| Indeks UV | WHO: *Radiation: The ultraviolet (UV) index* dan [3] (UV 8 ke atas: hindari luar ruangan siang hari, cari teduh, baju, tabir surya, dan topi wajib) |
| Heat index | U.S. National Weather Service: *Heat Safety* (minum air meski tidak haus, ruangan sejuk/ber-AC, pakaian ringan, periksa lansia dan anak) |
| Kualitas udara | U.S. EPA AirNow: pernyataan kehati-hatian AQI dan [7] (101–150: kelompok sensitif mengurangi aktivitas berat dan lama; mulai 151: kelompok sensitif menghindari, semua orang mengurangi) |
| Peringatan dini BMKG | [9]: ikuti arahan BMKG dan BPBD setempat selama peringatan berlaku |

## Aplikasi sejenis

| Aplikasi | Yang ditawarkan | Kekurangan | Keunggulan SWASANA |
|---|---|---|---|
| Info BMKG dan aplikasi cuaca umum | Prakiraan cuaca nasional dan regional dalam bentuk angka | Informatif pasif: tidak menilai tingkat bahaya dan tidak memberi saran perlindungan diri | Data mentah langsung diterjemahkan menjadi status Aman / Waspada / Bahaya beserta alasan dan saran tindakan |
| Aplikasi cuaca desktop C#/WPF open-source di GitHub | Tampilan data cuaca desktop standar | Fokus pada penayangan data, tanpa penilaian risiko | Mesin penilaian risiko berbasis aturan BMKG, WHO, NOAA, dan US EPA, ditambah riwayat pengecekan di PostgreSQL |

## Rancangan sistem

### Arsitektur

Tampilan (Windows Forms) memakai lapisan layanan untuk data cuaca dan penilaian risiko, dan lapisan akses data yang berbicara ke Supabase lewat REST API.

![Arsitektur](docs/diagram/arsitektur.png)

### Use case

![Use case](docs/diagram/use-case.png)

### Alur cek cuaca (activity diagram)

![Alur cek cuaca](docs/diagram/alur-cek-cuaca.png)

## Basis data

Enam tabel di PostgreSQL (Supabase). Tabel dan data awal dibuat dengan `database/swasana_schema.sql`, lalu aturan Row Level Security dipasang dengan `database/supabase_api.sql`.

![ERD](docs/diagram/erd.png)

| Relasi | Kardinalitas | Keterangan |
|---|---|---|
| users – locations | 1 : N | Satu pengguna memantau banyak lokasi, termasuk lokasi favorit |
| locations – weather_data | 1 : N | Setiap pengecekan menghasilkan satu data cuaca untuk lokasi itu |
| risk_levels – weather_data | 1 : N | Setiap data cuaca diklasifikasikan ke satu tingkat risiko |
| risk_levels – recommendations | 1 : N | Satu tingkat risiko memiliki beberapa saran tindakan |
| weather_data – search_history | 1 : N | Setiap data cuaca dicatat di riwayat |
| users – search_history | 1 : N | Riwayat terpisah untuk setiap pengguna |

## Class diagram

### Model dan akses data

`BaseRepository<T>` menulis fungsi ambil data sekali lalu diwariskan ke `UserRepository` dan `LocationRepository`; koneksi disimpan `private` di `DatabaseContext` (encapsulation).

![Class diagram model dan akses data](docs/diagram/class-model-data.png)

### Layanan dan aturan risiko

`RiskEvaluator` menyimpan enam objek turunan `RiskRule` dalam satu daftar dan memanggil `Evaluate()` milik masing-masing (polymorphism).

![Class diagram layanan](docs/diagram/class-layanan.png)

Sumber semua diagram (format Mermaid) ada di folder [`docs/diagram`](https://github.com/dnday/Junpro6/tree/main/docs/diagram) sehingga mudah diperbarui.

## Pengujian

- **Pengujian fungsional**: 22 skenario dijalankan otomatis pada aplikasi hasil rilis, mulai dari database kosong; semuanya lulus. Rincian di [PENGUJIAN.md](https://github.com/dnday/Junpro6/blob/main/PENGUJIAN.md).
- **Pengujian unit**: 79 test (batas aturan risiko, pembacaan data Open-Meteo dan BMKG, akses Supabase API, ekspor CSV, dan lainnya); semuanya lulus.

## Teknologi

| Bagian | Teknologi |
|---|---|
| Aplikasi | C#, .NET 10, Windows Forms |
| Basis data | PostgreSQL di Supabase (online), diakses lewat Supabase REST API dan Auth |
| Data cuaca | Open-Meteo: Geocoding, Forecast, Air Quality; BMKG: peringatan dini cuaca (CAP) |
| Lokasi | Layanan lokasi Windows, BigDataCloud (nama tempat), OpenStreetMap Nominatim (cadangan pencarian) |
| Tampilan | Ikon Meteocons, animasi FluentTransitions |
| Pengujian | xUnit, UI Automation |

## Struktur repositori

| Folder / file | Isi |
|---|---|
| `Swasana/` | Aplikasi Windows Forms: halaman (`Form*.cs`), tema, ikon, dan animasi |
| `Swasana/Models/` | Class data: `User`, `Location`, `WeatherData`, `SearchHistory`, `RiskLevel`, prakiraan |
| `Swasana/Data/` | Akses database: `DatabaseContext`, `BaseRepository` dan turunannya, `DatabaseSetup` |
| `Swasana/Services/` | Layanan: data cuaca (Open-Meteo), aturan risiko, saran tindakan, riwayat, ekspor CSV |
| `Swasana.Tests/` | Unit test xUnit |
| `database/` | Skema SQL (ikut tertanam di aplikasi) dan skrip akun aplikasi Supabase |
| `docs/` | Halaman GitHub Pages, diagram, dan screenshot pengujian |
| `PANDUAN.md`, `PENGUJIAN.md` | Panduan pemakaian dan hasil pengujian |

Menjalankan dari kode sumber: `dotnet run --project Swasana`; menjalankan test: `dotnet test Swasana.Tests`.

## Tim

Kelompok 6. Ketua kelompok: Marcelinus Dinoglide Yoga Prakoso.

| Nama | NIM | Peran |
|---|---|---|
| Marcelinus Dinoglide Yoga Prakoso | 24/533842/TK/59152 | Software Architect & Team Lead |
| Raka Bagus Samudra | 24/543213/TK/60349 | Backend Developer |
| Muhammad Izzuddin Prakoso | 24/537712/TK/59618 | Frontend Developer |

## Kredit

- Data cuaca, kualitas udara, dan geocoding: [Open-Meteo](https://open-meteo.com) (CC BY 4.0)
- Peringatan dini cuaca: [BMKG](https://www.bmkg.go.id/alerts/nowcast/id)
- Nama tempat dari koordinat: [BigDataCloud](https://www.bigdatacloud.com)
- Ikon cuaca dan animasinya: [Meteocons](https://github.com/basmilius/meteocons) oleh Bas Milius (MIT)
- Ikon aplikasi: [Fluent Emoji](https://github.com/microsoft/fluentui-emoji) oleh Microsoft (MIT)
- Pencarian lokasi cadangan: [OpenStreetMap Nominatim](https://nominatim.openstreetmap.org) (data © kontributor OpenStreetMap, ODbL)
- Animasi: [FluentTransitions](https://github.com/awaescher/FluentTransitions) (MIT)

## Lisensi

Kode SWASANA dirilis dengan [lisensi MIT](https://github.com/dnday/Junpro6/blob/main/LICENSE). Komponen pihak ketiga di atas memakai lisensinya masing-masing.
