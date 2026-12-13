using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.ViewModels;

public class MuayeneViewModel
{
    public int RandevuId { get; set; }

    [Required(ErrorMessage = "Muayene notu boş bırakılamaz.")]
    [StringLength(2000, ErrorMessage = "Not en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string MuayeneNotu { get; set; } = string.Empty;
}
