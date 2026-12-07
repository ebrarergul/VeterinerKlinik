using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinik.Models;

public enum RandevuDurumu
{
    Bekliyor,
    Onaylandi,
    Reddedildi,
    Tamamlandi,
    IptalEdildi
}

public class Randevu
{
    public int Id { get; set; }

    [Display(Name = "Hayvan")]
    public int HayvanId { get; set; }

    [ValidateNever]
    public Hayvan? Hayvan { get; set; }

    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [ValidateNever]
    public Hizmet? Hizmet { get; set; }

    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }

    [ValidateNever]
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Başlangıç")]
    public DateTime Baslangic { get; set; }

    // başlangıç + hizmet süresi, çakışma kontrolü için ayrıca tutuyorum
    [Display(Name = "Bitiş")]
    public DateTime Bitis { get; set; }

    // hizmetin ücreti sonradan değişse de randevudaki ücret aynı kalsın diye kopyalanıyor
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(2000)]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    [Display(Name = "Oluşturulma")]
    public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;
}
