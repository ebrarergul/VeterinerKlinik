using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinik.Models;

// identity'nin kullanıcı sınıfına ad soyad ekledim
public class Kullanici : IdentityUser
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    public ICollection<Hayvan> Hayvanlar { get; set; } = new List<Hayvan>();
}
