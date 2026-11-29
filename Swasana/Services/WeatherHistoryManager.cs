using System.Data;
using System.Globalization;
using Swasana.Data;
using Swasana.Models;

namespace Swasana.Services;

public class WeatherHistoryManager
{
    private readonly DatabaseContext context;
    private readonly LocationRepository locations;

    public WeatherHistoryManager(DatabaseContext context)
    {
        this.context = context;
        locations = new LocationRepository(context);
    }

    // Simpan satu hasil cek cuaca: lokasi (dipakai ulang kalau sudah ada) -> weather_data -> search_history.
    public void saveHistory(User user, Location location, WeatherData data, string? note = null)
    {
        var saved = locations.FindByUserAndCity(user.UserId, location.Name);
        if (saved == null)
        {
            location.UserId = user.UserId;
            saved = locations.Insert(location);
        }

        var cuaca = context.post("weather_data", new
        {
            location_id = saved.LocationId,
            risk_id = (int)data.RiskLevel,
            temperature = Math.Round((decimal)data.Temperature, 2),
            humidity = Math.Round((decimal)data.Humidity, 2),
            wind_speed = Math.Round((decimal)data.WindSpeed, 2),
            rainfall = Math.Round((decimal)data.Rainfall, 2),
            recorded_at = (data.Timestamp == default ? DateTime.Now : data.Timestamp).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)
        });

        data.WeatherId = Convert.ToInt64(cuaca.Tables[0].Rows[0]["weather_id"]);
        data.LocationId = saved.LocationId;

        context.post("search_history", new { user_id = user.UserId, weather_id = data.WeatherId, note });
    }

    // Suhu maksimum & minimum per hari (14 hari terakhir yang ada datanya), bisa disaring dengan potongan nama lokasi.
    // RLS hanya mengembalikan weather_data milik pengguna yang masuk; pengelompokan per hari dilakukan di sini.
    public List<(DateTime Tanggal, double Maks, double Min)> getTrenHarian(User user, string kataKunci)
    {
        var ds = context.get($"weather_data?select=recorded_at,temperature,locations!inner(city_name,user_id)&locations.user_id=eq.{user.UserId}&temperature=not.is.null");
        return HitungTren(ds.Tables[0].Rows.Cast<DataRow>()
            .Select(r => (Convert.ToString(r["city_name"]) ?? "", Convert.ToDateTime(r["recorded_at"], CultureInfo.InvariantCulture), Convert.ToDouble(r["temperature"]))), kataKunci);
    }

    public static List<(DateTime Tanggal, double Maks, double Min)> HitungTren(IEnumerable<(string Kota, DateTime Waktu, double Suhu)> data, string kataKunci) =>
        data.Where(d => d.Kota.Contains(kataKunci, StringComparison.OrdinalIgnoreCase))
            .GroupBy(d => d.Waktu.Date)
            .OrderByDescending(g => g.Key).Take(14).OrderBy(g => g.Key)
            .Select(g => (g.Key, g.Max(d => d.Suhu), g.Min(d => d.Suhu)))
            .ToList();

    public List<SearchHistory> getHistory(User user)
    {
        var ds = context.get(
            "search_history?select=history_id,user_id,weather_id,searched_at,note," +
            $"weather_data(temperature,rainfall,wind_speed,risk_id,locations(city_name))&user_id=eq.{user.UserId}&order=searched_at.desc");

        return ds.Tables[0].Rows.Cast<DataRow>().Select(row => new SearchHistory
        {
            HistoryId = Convert.ToInt64(row["history_id"]),
            UserId = Convert.ToInt32(row["user_id"]),
            WeatherId = Convert.ToInt64(row["weather_id"]),
            SearchedAt = Convert.ToDateTime(row["searched_at"], CultureInfo.InvariantCulture),
            Note = row["note"] as string,
            CityName = Convert.ToString(row["city_name"]) ?? "",
            Temperature = row["temperature"] is DBNull ? 0 : Convert.ToDouble(row["temperature"]),
            Rainfall = row["rainfall"] is DBNull ? 0 : Convert.ToDouble(row["rainfall"]),
            WindSpeed = row["wind_speed"] is DBNull ? 0 : Convert.ToDouble(row["wind_speed"]),
            RiskLevel = (RiskLevel)Convert.ToInt32(row["risk_id"])
        }).ToList();
    }
}
