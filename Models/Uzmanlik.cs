using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

// küçük hayvan, egzotik hayvan, cerrahi, dermatoloji...
public class Uzmanlik
{
    public int Id { get; set; }

    [Required]
    [StringLength(50)]
    [Display(Name = "Uzmanlık")]
    public string Ad { get; set; } = string.Empty;

    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
