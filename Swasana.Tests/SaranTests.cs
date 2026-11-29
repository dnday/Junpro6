using Swasana.Models;
using Swasana.Services;

namespace Swasana.Tests;

public class SaranTests
{
    private static readonly List<Saran> Semua = new()
    {
        new(RiskLevel.Aman, null, "aktivitas", "aman", "BMKG"),
        new(RiskLevel.Waspada, "Indeks UV", "aktivitas", "uv waspada", "WHO"),
        new(RiskLevel.Bahaya, "Indeks UV", "aktivitas", "uv bahaya", "WHO"),
        new(RiskLevel.Bahaya, "Curah hujan", "perlindungan diri", "hujan bahaya", "BNPB"),
        new(RiskLevel.Waspada, "Curah hujan", "aktivitas", "hujan waspada", "BNPB"),
    };

    [Fact]
    public void Aman_HanyaSaranUmum()
    {
        var hasil = ActionRecommender.Pilih(Semua, RiskLevel.Aman, new[] { ("Indeks UV", RiskLevel.Aman) });
        Assert.Equal(new[] { "aman" }, hasil.Select(s => s.Teks));
    }

    [Fact]
    public void TiapAturanTerpicu_SesuaiLevelnyaSendiri_BahayaDulu()
    {
        var hasil = ActionRecommender.Pilih(Semua, RiskLevel.Bahaya,
            new[] { ("Indeks UV", RiskLevel.Waspada), ("Curah hujan", RiskLevel.Bahaya), ("Kualitas udara", RiskLevel.Aman) });
        Assert.Equal(new[] { "hujan bahaya", "uv waspada" }, hasil.Select(s => s.Teks));
    }
}
