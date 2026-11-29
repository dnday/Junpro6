using Swasana.Services;

namespace Swasana.Tests;

public class SandiTests
{
    [Fact]
    public void Hash_BisaDiverifikasi_DanTidakMenyimpanPasswordAsli()
    {
        var h = Sandi.Hash("rahasia123");
        Assert.DoesNotContain("rahasia123", h);
        Assert.True(Sandi.Cocok("rahasia123", h));
        Assert.False(Sandi.Cocok("rahasia124", h));
        Assert.NotEqual(h, Sandi.Hash("rahasia123"));   // salt acak
        Assert.False(Sandi.Cocok("rahasia123", "bukan-format"));
    }
}
