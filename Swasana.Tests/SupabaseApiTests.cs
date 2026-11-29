using System.Text.Json;
using Swasana;
using Swasana.Data;
using Swasana.Services;

namespace Swasana.Tests;

public class SupabaseApiTests
{
    [Fact]
    public void KeDataSet_RelasiDiratakan_NullJadiDBNull()
    {
        var json = JsonDocument.Parse("""
            [{"history_id":7,"note":null,"searched_at":"2026-11-29T22:18:57.5",
              "weather_data":{"temperature":31.5,"risk_id":2,"locations":{"city_name":"Sleman"}}}]
            """).RootElement;
        var row = DatabaseContext.KeDataSet(json).Tables[0].Rows[0];
        Assert.Equal(7L, row["history_id"]);
        Assert.Equal(DBNull.Value, row["note"]);
        Assert.Equal(31.5, Convert.ToDouble(row["temperature"]));
        Assert.Equal("Sleman", row["city_name"]);
        Assert.Equal(new DateTime(2026, 11, 29, 22, 18, 57, 500), Convert.ToDateTime(row["searched_at"], System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void KeDataSet_ArrayKosongTetapPunyaTabel()
    {
        var ds = DatabaseContext.KeDataSet(JsonDocument.Parse("[]").RootElement);
        Assert.Empty(ds.Tables[0].Rows);
    }

    [Fact]
    public void Nilai_FilterTidakBisaDisisipi()
    {
        Assert.Equal("Selagan%20Raya%2C%20Bengkulu%26user_id%3Deq.1", DatabaseContext.Nilai("Selagan Raya, Bengkulu&user_id=eq.1"));
    }

    [Theory]
    [InlineData("marcel", true)]
    [InlineData("raka.bagus_01", true)]
    [InlineData("ab", false)]
    [InlineData("pakai spasi", false)]
    [InlineData("a@b", false)]
    public void UsernameValid(string username, bool harapan)
    {
        Assert.Equal(harapan, FormLogin.UsernameValid(username));
    }

    [Fact]
    public void HitungTren_SaringKotaDanMaksMinPerHari()
    {
        var d1 = new DateTime(2026, 11, 28, 9, 0, 0);
        var tren = WeatherHistoryManager.HitungTren(new[]
        {
            ("Sleman", d1, 30.0), ("Sleman", d1.AddHours(5), 33.0),
            ("Bandung", d1, 20.0), ("SLEMAN", d1.AddDays(1), 29.0)
        }, "sleman");
        Assert.Equal(2, tren.Count);
        Assert.Equal((d1.Date, 33.0, 30.0), tren[0]);
        Assert.Equal(29.0, tren[1].Maks);
    }
}
