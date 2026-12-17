namespace VeterinerKlinik.Models.ViewModels;

public record AsiHatirlatma(int HayvanId, string HayvanAdi, string Emoji, string AsiAdi, DateOnly Tarih, int KalanGun)
{
    public string RozetSinifi => KalanGun <= 0 ? "text-bg-danger" : KalanGun <= 7 ? "text-bg-warning" : "text-bg-light border";

    public string Metin => KalanGun < 0 ? $"{-KalanGun} gün gecikti"
                         : KalanGun == 0 ? "bugün"
                         : $"{KalanGun} gün kaldı";
}

public class AnaSayfaViewModel
{
    public List<Hizmet> Hizmetler { get; set; } = new();
    public int VeterinerSayisi { get; set; }

    // aşağıdakiler sadece üye giriş yaptıysa dolduruluyor
    public Randevu? SiradakiRandevu { get; set; }
    public int YaklasanRandevuSayisi { get; set; }
    public int HayvanSayisi { get; set; }
    public List<AsiHatirlatma> AsiHatirlatmalari { get; set; } = new();
}
