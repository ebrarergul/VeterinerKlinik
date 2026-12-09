using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.ViewModels;

// veteriner eklerken aynı formda giriş hesabı da açıldığı için entity yerine bunu kullanıyorum
public class VeterinerFormViewModel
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
    public int? KlinikId { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [Display(Name = "Giriş E-postası")]
    public string? Email { get; set; }

    [StringLength(50, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalı.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    [Display(Name = "Uzmanlık Alanları")]
    public List<int> SeciliUzmanliklar { get; set; } = new();

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SeciliHizmetler { get; set; } = new();
}
