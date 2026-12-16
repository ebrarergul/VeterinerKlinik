using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

// hayvanlarla ilgili yetki kuralları burada, sayfalar / api / mcp hepsi bu sınıfı kullanıyor
public class HayvanServisi(ApplicationDbContext db)
{
    // kullanıcının görmeye yetkisi olan hayvanlar
    public IQueryable<Hayvan> ErisilebilirHayvanlar(ClaimsPrincipal kullanici)
    {
        var kullaniciId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);

        if (kullanici.IsInRole(Roller.Admin))
            return db.Hayvanlar;

        // veteriner sadece kendisinden randevu alınmış hayvanları görebilir, iptal edilen veya reddedilen randevu sayılmaz
        if (kullanici.IsInRole(Roller.Veteriner))
            return db.Hayvanlar.Where(h => h.Randevular.Any(r => r.Veteriner!.KullaniciId == kullaniciId
                                                              && r.Durum != RandevuDurumu.IptalEdildi
                                                              && r.Durum != RandevuDurumu.Reddedildi));

        // üye sadece kendi hayvanlarını görebilir
        return db.Hayvanlar.Where(h => h.SahipId == kullaniciId);
    }

    // id ile hayvan getirirken de aynı filtre kullanılıyor, başkasının hayvanı ise null döner
    public Task<Hayvan?> HayvanGetir(ClaimsPrincipal kullanici, int id)
    {
        return ErisilebilirHayvanlar(kullanici)
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == id);
    }

    public Task<bool> ErisebilirMi(ClaimsPrincipal kullanici, int hayvanId)
    {
        return ErisilebilirHayvanlar(kullanici).AnyAsync(h => h.Id == hayvanId);
    }

    // api ve mcp aracı aynı aşı takvimini kullanıyor
    public async Task<AsiTakvimiDto?> AsiTakvimiGetir(ClaimsPrincipal kullanici, int hayvanId)
    {
        var hayvan = await HayvanGetir(kullanici, hayvanId);
        if (hayvan == null)
            return null;

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        AsiDto Cevir(AsiKaydi a) => new(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi);

        return new AsiTakvimiDto(
            hayvan.Id,
            hayvan.Ad,
            hayvan.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih).Select(Cevir).ToList(),
            hayvan.AsiKayitlari.Where(a => a.SonrakiDozTarihi >= bugun).OrderBy(a => a.SonrakiDozTarihi).Select(Cevir).ToList(),
            hayvan.AsiKayitlari.Where(a => a.SonrakiDozTarihi < bugun).OrderBy(a => a.SonrakiDozTarihi).Select(Cevir).ToList());
    }

    // hayvanın bilgilerini sadece sahibi ve admin değiştirebilir, veteriner sadece görüntüler
    public bool BilgileriDuzenleyebilir(ClaimsPrincipal kullanici, Hayvan hayvan)
    {
        return kullanici.IsInRole(Roller.Admin)
            || hayvan.SahipId == kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}
