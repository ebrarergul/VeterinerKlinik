namespace VeterinerKlinik.Models;

public static class RandevuGorunum
{
    public static string Metin(this RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "Bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        _ => "İptal Edildi"
    };

    // bootstrap rozet renkleri
    public static string RozetSinifi(this RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "text-bg-warning",
        RandevuDurumu.Onaylandi => "text-bg-success",
        RandevuDurumu.Reddedildi => "text-bg-danger",
        RandevuDurumu.Tamamlandi => "text-bg-primary",
        _ => "text-bg-secondary"
    };

    // saati geçmiş ama durumu güncellenmemiş randevular ekranda gerçek durumlarıyla görünsün
    public static string GorunenMetin(this Randevu randevu) => randevu.Durum switch
    {
        RandevuDurumu.Bekliyor when randevu.Baslangic <= DateTime.Now => "Onaylanmadı",
        RandevuDurumu.Onaylandi when randevu.Baslangic <= DateTime.Now => "Muayene notu bekleniyor",
        _ => randevu.Durum.Metin()
    };

    public static string GorunenRozet(this Randevu randevu) => randevu.Durum switch
    {
        RandevuDurumu.Bekliyor when randevu.Baslangic <= DateTime.Now => "text-bg-secondary",
        RandevuDurumu.Onaylandi when randevu.Baslangic <= DateTime.Now => "text-bg-info",
        _ => randevu.Durum.RozetSinifi()
    };
}
