namespace VeterinerKlinik.Models;

// listelerde ve detay sayfasında kullanılan küçük yardımcılar
public static class HayvanGorunum
{
    public static string YasMetni(this Hayvan hayvan)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var ay = (bugun.Year - hayvan.DogumTarihi.Year) * 12 + bugun.Month - hayvan.DogumTarihi.Month;
        if (bugun.Day < hayvan.DogumTarihi.Day)
            ay--;

        if (ay < 1)
            return "Yeni doğmuş";
        if (ay < 12)
            return $"{ay} aylık";
        return $"{ay / 12} yaşında";
    }

    public static string TurEmojisi(this Hayvan hayvan) => hayvan.Tur.Trim().ToLower() switch
    {
        "kedi" => "🐱",
        "köpek" => "🐶",
        "kuş" or "muhabbet kuşu" or "papağan" => "🐦",
        "tavşan" => "🐰",
        "hamster" => "🐹",
        "balık" => "🐟",
        "kaplumbağa" => "🐢",
        _ => "🐾"
    };

    // en yakın tarihli, henüz yapılmamış doz
    public static AsiKaydi? YaklasanAsi(this Hayvan hayvan)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        return hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .FirstOrDefault();
    }

    public static int GecikmisAsiSayisi(this Hayvan hayvan)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        return hayvan.AsiKayitlari.Count(a => a.SonrakiDozTarihi < bugun);
    }
}
