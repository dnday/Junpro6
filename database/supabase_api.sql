-- SWASANA lewat Supabase API (REST + Auth). Jalankan SEKALI di Supabase SQL Editor (akun pemilik),
-- setelah swasana_schema.sql. Aman dijalankan ulang.
--
-- Aplikasi tidak lagi memegang password database. Ia memakai anon key (publik) + token login Supabase Auth.
-- Row Level Security di bawah memastikan setiap pengguna hanya bisa membaca/menambah/mengubah datanya sendiri,
-- karena identitas pemanggil diambil dari token (auth.uid()), bukan dari id yang dikirim aplikasi.

-- 1. Hubungkan baris users dengan akun Supabase Auth. Diisi otomatis dari token saat INSERT.
ALTER TABLE users ADD COLUMN IF NOT EXISTS auth_id UUID UNIQUE DEFAULT auth.uid()
    REFERENCES auth.users(id) ON DELETE CASCADE;

-- 2. user_id milik pemanggil (SECURITY DEFINER supaya bisa dipakai di policy tanpa rekursi RLS)
CREATE OR REPLACE FUNCTION swasana_user_id() RETURNS INTEGER
LANGUAGE sql STABLE SECURITY DEFINER SET search_path = public AS $$
    SELECT user_id FROM users WHERE auth_id = auth.uid()
$$;
REVOKE ALL ON FUNCTION swasana_user_id() FROM PUBLIC;
GRANT EXECUTE ON FUNCTION swasana_user_id() TO authenticated;

-- 3. Hak tabel untuk pengguna yang sudah login (role authenticated). Tidak ada DELETE.
--    Role anon (belum login) tidak diberi policy apa pun, jadi tidak bisa membaca data.
GRANT USAGE ON SCHEMA public TO authenticated;
GRANT SELECT, INSERT ON users TO authenticated;
GRANT SELECT, INSERT, UPDATE ON locations TO authenticated;
GRANT SELECT, INSERT ON weather_data, search_history TO authenticated;
GRANT SELECT ON risk_levels, recommendations TO authenticated;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO authenticated;

-- 4. Policy per pengguna
DROP POLICY IF EXISTS swasana_users_sendiri ON users;
CREATE POLICY swasana_users_sendiri ON users FOR ALL TO authenticated
    USING (auth_id = auth.uid()) WITH CHECK (auth_id = auth.uid());

DROP POLICY IF EXISTS swasana_lokasi_sendiri ON locations;
CREATE POLICY swasana_lokasi_sendiri ON locations FOR ALL TO authenticated
    USING (user_id = swasana_user_id()) WITH CHECK (user_id = swasana_user_id());

DROP POLICY IF EXISTS swasana_cuaca_sendiri ON weather_data;
CREATE POLICY swasana_cuaca_sendiri ON weather_data FOR ALL TO authenticated
    USING (location_id IN (SELECT location_id FROM locations WHERE user_id = swasana_user_id()))
    WITH CHECK (location_id IN (SELECT location_id FROM locations WHERE user_id = swasana_user_id()));

DROP POLICY IF EXISTS swasana_riwayat_sendiri ON search_history;
CREATE POLICY swasana_riwayat_sendiri ON search_history FOR ALL TO authenticated
    USING (user_id = swasana_user_id()) WITH CHECK (user_id = swasana_user_id());

DROP POLICY IF EXISTS swasana_baca_risiko ON risk_levels;
CREATE POLICY swasana_baca_risiko ON risk_levels FOR SELECT TO authenticated USING (true);

DROP POLICY IF EXISTS swasana_baca_saran ON recommendations;
CREATE POLICY swasana_baca_saran ON recommendations FOR SELECT TO authenticated USING (true);

-- 5. Muat ulang skema PostgREST supaya kolom/relasi baru langsung terbaca API
NOTIFY pgrst, 'reload schema';
