using Swasana.Models;
using Swasana.Services;

namespace Swasana.Tests;

public class PemberitahuanTests
{
    [Fact]
    public void Status_HanyaSaatTidakAmanDanBerubah()
    {
        Assert.True(Pemberitahuan.StatusPerluDiberitahu(null, RiskLevel.Waspada));
        Assert.True(Pemberitahuan.StatusPerluDiberitahu(RiskLevel.Waspada, RiskLevel.Bahaya));
        Assert.False(Pemberitahuan.StatusPerluDiberitahu(RiskLevel.Bahaya, RiskLevel.Bahaya));
        Assert.False(Pemberitahuan.StatusPerluDiberitahu(RiskLevel.Bahaya, RiskLevel.Aman));
    }

    [Fact]
    public void Gempa_HanyaM5BaruSetelahTerakhirDilihat()
    {
        var t = new DateTimeOffset(2026, 11, 29, 15, 0, 0, TimeSpan.Zero);
        Gempa G(double m, int menit) => new(t.AddMinutes(menit), m, "10 km", "X", "-", "-");
        Assert.True(Pemberitahuan.GempaPerluDiberitahu(G(5.1, 1), t));
        Assert.False(Pemberitahuan.GempaPerluDiberitahu(G(4.9, 1), t));
        Assert.False(Pemberitahuan.GempaPerluDiberitahu(G(6.0, 0), t));
    }
}
