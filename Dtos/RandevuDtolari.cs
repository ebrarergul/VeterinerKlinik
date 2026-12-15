using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Dtos;

public record RandevuDto(
    int Id,
    string Hayvan,
    string Hizmet,
    string Veteriner,
    DateTime Baslangic,
    DateTime Bitis,
    decimal Ucret,
    string Durum,
    string? MuayeneNotu);

public class RandevuOlusturDto
{
    [Required(ErrorMessage = "hayvanId zorunlu.")]
    public int? HayvanId { get; set; }

    [Required(ErrorMessage = "hizmetId zorunlu.")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "veterinerId zorunlu.")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "baslangic zorunlu.")]
    public DateTime? Baslangic { get; set; }
}

public record UygunHekimDto(int VeterinerId, string AdSoyad, List<string> BosSaatler);

public record AsiDto(int Id, string AsiAdi, DateOnly YapildigiTarih, DateOnly? SonrakiDozTarihi);

public record AsiTakvimiDto(
    int HayvanId,
    string Hayvan,
    List<AsiDto> Yapilanlar,
    List<AsiDto> Yaklasanlar,
    List<AsiDto> Gecikenler);

public record HizmetRaporDto(string Hizmet, int RandevuSayisi, int TamamlananSayisi, decimal Ciro);
