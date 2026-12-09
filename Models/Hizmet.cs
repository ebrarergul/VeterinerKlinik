using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinik.Models;

// muayene, aşı, kısırlaştırma gibi klinikte verilen hizmetler
public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    // çakışma hesabında bu süre kullanılıyor
    [Required(ErrorMessage = "Süre zorunludur.")]
    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalı.")]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Required(ErrorMessage = "Ücret zorunludur.")]
    [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100.000 arasında olmalı.")]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    [Required(ErrorMessage = "Klinik seçin.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [ValidateNever]
    public Klinik? Klinik { get; set; }

    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
