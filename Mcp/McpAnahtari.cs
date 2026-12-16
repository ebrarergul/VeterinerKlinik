using System.Security.Cryptography;
using System.Text;

namespace VeterinerKlinik.Mcp;

public static class McpAnahtari
{
    // tahmin edilemeyecek rastgele bir anahtar üretiyor
    public static string Olustur()
    {
        var baytlar = RandomNumberGenerator.GetBytes(32);
        return "pv_" + Convert.ToBase64String(baytlar).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    // veritabanına anahtarın kendisi yerine özeti yazılıyor, veritabanı ele geçse bile anahtar okunamaz
    public static string Ozetle(string anahtar)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));
    }
}
