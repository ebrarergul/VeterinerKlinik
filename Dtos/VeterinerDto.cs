namespace VeterinerKlinik.Dtos;

// api entity yerine bu sınıfları döndürüyor, ilişkili tablolar ve hesap bilgileri dışarı çıkmıyor
public record VeterinerDto(
    int Id,
    string AdSoyad,
    string? Telefon,
    string Klinik,
    List<string> Uzmanliklar,
    List<string> Hizmetler);
