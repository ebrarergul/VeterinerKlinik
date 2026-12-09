using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinik.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [StringLength(20)]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "Klinik seçin.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [ValidateNever]
    public Klinik? Klinik { get; set; }

    // veterinerin sisteme giriş yaptığı hesap (randevu onayı için)
    public string? KullaniciId { get; set; }

    [ValidateNever]
    public Kullanici? Kullanici { get; set; }

    public ICollection<Uzmanlik> Uzmanliklar { get; set; } = new List<Uzmanlik>();
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<CalismaSaati> CalismaSaatleri { get; set; } = new List<CalismaSaati>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
