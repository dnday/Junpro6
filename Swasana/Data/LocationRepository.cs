using System.Data;
using Swasana.Models;

namespace Swasana.Data;

// Proses "simpan & ambil lokasi pantauan" milik user.
public class LocationRepository : BaseRepository<Location>
{
    public LocationRepository(DatabaseContext context) : base(context) { }

    protected override string TableName => "locations";
    protected override string IdColumn => "location_id";

    public override Location Insert(Location location)
    {
        var (lat, lon) = location.getCoordinates();

        var ds = Context.post("locations", new
        {
            user_id = location.UserId,
            city_name = location.Name,
            latitude = Math.Round((decimal)lat, 6),
            longitude = Math.Round((decimal)lon, 6)
        });

        location.LocationId = Convert.ToInt32(ds.Tables[0].Rows[0]["location_id"]);
        return location;
    }

    public List<Location> GetByUser(int userId)
    {
        return MapRows(Context.get($"locations?user_id=eq.{userId}&order=location_id"));
    }

    public Location? GetTerakhirDicek(int userId)
    {
        // search_history -> weather_data -> locations lewat relasi foreign key (embed PostgREST)
        return MapRows(Context.get(
            $"search_history?select=weather_data(locations(*))&user_id=eq.{userId}&order=searched_at.desc&limit=1")).FirstOrDefault();
    }

    // ===== Lokasi favorit =====
    public List<Location> GetFavorites(int userId)
    {
        return MapRows(Context.get($"locations?user_id=eq.{userId}&is_favorite=is.true&order=city_name"));
    }

    // Tandai / lepas favorit; lokasi dibuat dulu kalau belum pernah disimpan
    public void SetFavorite(int userId, Location location, bool favorit)
    {
        var saved = FindByUserAndCity(userId, location.Name);
        if (saved == null)
        {
            location.UserId = userId;
            saved = Insert(location);
        }
        Context.patch($"locations?location_id=eq.{saved.LocationId}", new { is_favorite = favorit });
    }

    public Location? FindByUserAndCity(int userId, string cityName)
    {
        return MapRows(Context.get(
            $"locations?user_id=eq.{userId}&city_name=eq.{DatabaseContext.Nilai(cityName)}&limit=1")).FirstOrDefault();
    }

    protected override Location MapRow(DataRow row)
    {
        var location = new Location
        {
            LocationId = Convert.ToInt32(row["location_id"]),
            UserId = Convert.ToInt32(row["user_id"]),
            Name = Convert.ToString(row["city_name"]) ?? ""
        };
        // Lewat setLocation() supaya validasi rentang koordinat tetap berlaku
        location.setLocation(Convert.ToDouble(row["latitude"]), Convert.ToDouble(row["longitude"]));
        return location;
    }
}
