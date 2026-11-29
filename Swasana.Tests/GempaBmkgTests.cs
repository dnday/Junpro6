using Swasana.Services;

namespace Swasana.Tests;

public class GempaBmkgTests
{
    [Fact]
    public void Baca_ObjekTunggalDanArray()
    {
        const string satu = """{"Infogempa":{"gempa":{"DateTime":"2026-11-29T15:18:57+00:00","Magnitude":"5.1","Kedalaman":"10 km","Wilayah":"32 km Tenggara BOLSEL-SULUT","Potensi":"Tidak berpotensi tsunami","Dirasakan":"-"}}}""";
        var g = Assert.Single(GempaBmkg.Baca(satu));
        Assert.Equal(5.1, g.Magnitudo);
        Assert.Equal(new DateTimeOffset(2026, 11, 29, 15, 18, 57, TimeSpan.Zero), g.Waktu);
        Assert.Equal("-", g.Dirasakan);

        const string banyak = """{"Infogempa":{"gempa":[{"DateTime":"2026-11-29T15:18:57+00:00","Magnitude":"5.1","Kedalaman":"10 km","Wilayah":"A","Potensi":"-"},{"DateTime":"2026-11-29T01:30:49+00:00","Magnitude":"5.2","Kedalaman":"10 km","Wilayah":"B","Potensi":"-"}]}}""";
        var d = GempaBmkg.Baca(banyak);
        Assert.Equal(2, d.Count);
        Assert.Equal("", d[1].Dirasakan);   // gempaterkini tidak punya kolom Dirasakan
    }
}
