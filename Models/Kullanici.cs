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

    // mcp istemcisinin kullandığı anahtarın kendisi değil sha256 özeti saklanıyor
    [StringLength(64)]
    public string? McpAnahtarOzeti { get; set; }

    public ICollection<Hayvan> Hayvanlar { get; set; } = new List<Hayvan>();
}
