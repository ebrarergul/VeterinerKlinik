using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinik.Models;

// hekimin müsait olduğu gün ve saat aralığı, randevular sadece bu aralıklara verilir
public class CalismaSaati
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }

    [ValidateNever]
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly Baslangic { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly Bitis { get; set; }
}
