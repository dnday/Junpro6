using System.Security.Cryptography;

namespace Swasana.Services;

// Hash password dengan PBKDF2-SHA256 + salt acak. Format: pbkdf2$iterasi$salt$hash (base64)
public static class Sandi
{
    public const int PanjangMinimal = 6;
    private const int Iterasi = 100_000;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterasi, HashAlgorithmName.SHA256, 32);
        return $"pbkdf2${Iterasi}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool Cocok(string password, string simpanan)
    {
        var bagian = simpanan.Split('$');
        if (bagian.Length != 4 || bagian[0] != "pbkdf2" || !int.TryParse(bagian[1], out var iterasi)) return false;
        var harap = Convert.FromBase64String(bagian[3]);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(bagian[2]), iterasi, HashAlgorithmName.SHA256, harap.Length);
        return CryptographicOperations.FixedTimeEquals(hash, harap);
    }
}
