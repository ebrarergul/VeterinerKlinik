using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.ViewModels;

public class RandevuAlViewModel
{
    // doluysa form düzenleme modunda çalışıyor
    public int? RandevuId { get; set; }

    [Required(ErrorMessage = "Hayvan seçin.")]
    [Display(Name = "Hayvan")]
    public int? HayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Tarih seçin.")]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    // bu ikisi boş saat listesinden seçilince javascript ile dolduruluyor
    [Required(ErrorMessage = "Listeden uygun bir saat seçin.")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Listeden uygun bir saat seçin.")]
    public DateTime? Baslangic { get; set; }
}
