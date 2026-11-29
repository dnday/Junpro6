using System.Data;
using Swasana.Data;
using Swasana.Models;

namespace Swasana.Services;

// Satu saran tindakan dari tabel recommendations: berlaku untuk satu aturan (rule_name) pada satu level,
// dan mencantumkan sumber resminya. rule_name kosong = saran umum untuk status Aman.
public record Saran(RiskLevel Level, string? Aturan, string Kategori, string Teks, string Sumber);

public class ActionRecommender
{
    private readonly DatabaseContext context;

    // Seluruh saran dimuat sekali dari database (relasi 1:N risk_levels -> recommendations), lalu disaring di sini
    private List<Saran>? semua;

    public ActionRecommender(DatabaseContext context)
    {
        this.context = context;
    }

    public List<string> getRecommendation(RiskLevel level, IEnumerable<(string Nama, RiskLevel Level)> rincian) =>
        getRecommendationDetail(level, rincian).Select(s => s.Teks).ToList();

    // Saran untuk setiap aturan yang terpicu, sesuai level aturan itu sendiri.
    // Misalnya hujan Bahaya + UV Waspada -> saran hujan (Bahaya) dan saran UV (Waspada).
    public List<Saran> getRecommendationDetail(RiskLevel level, IEnumerable<(string Nama, RiskLevel Level)> rincian)
    {
        semua ??= Muat();
        return Pilih(semua, level, rincian);
    }

    public static List<Saran> Pilih(IEnumerable<Saran> semua, RiskLevel level, IEnumerable<(string Nama, RiskLevel Level)> rincian)
    {
        if (level == RiskLevel.Aman) return semua.Where(s => s.Aturan == null && s.Level == RiskLevel.Aman).ToList();
        var terpicu = rincian.Where(r => r.Level != RiskLevel.Aman).OrderByDescending(r => r.Level).ToList();
        return terpicu.SelectMany(r => semua.Where(s => s.Aturan == r.Nama && s.Level == r.Level)).ToList();
    }

    private List<Saran> Muat()
    {
        var ds = context.get("recommendations?select=risk_id,rule_name,category,action_text,source&order=rec_id");
        return ds.Tables[0].Rows.Cast<DataRow>().Select(r => new Saran(
            (RiskLevel)Convert.ToInt32(r["risk_id"]),
            r["rule_name"] as string,
            Convert.ToString(r["category"]) ?? "",
            Convert.ToString(r["action_text"]) ?? "",
            r["source"] as string ?? "")).ToList();
    }
}
