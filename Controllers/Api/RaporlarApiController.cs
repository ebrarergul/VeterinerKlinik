using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers.Api;

[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = Roller.Admin)]
public class RaporlarApiController(ApplicationDbContext db) : ControllerBase
{
    // GET api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
    // hizmet türüne göre randevu sayısı ve ciro, ciroya sadece tamamlanan randevular giriyor
    [HttpGet("hizmetler")]
    public async Task<ActionResult<List<HizmetRaporDto>>> HizmetRaporu(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic.HasValue && bitis.HasValue && bitis < baslangic)
            return BadRequest(new { mesaj = "Bitiş tarihi başlangıçtan önce olamaz." });

        var sorgu = db.Randevular.Where(r => r.Durum != RandevuDurumu.IptalEdildi && r.Durum != RandevuDurumu.Reddedildi);

        if (baslangic.HasValue)
            sorgu = sorgu.Where(r => r.Baslangic >= baslangic.Value.ToDateTime(TimeOnly.MinValue));
        if (bitis.HasValue)
            sorgu = sorgu.Where(r => r.Baslangic < bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));

        // filtreleme veritabanında, gruplama ve toplama bellekte (sqlite decimal toplamada sorun çıkarabiliyor)
        var satirlar = await sorgu
            .Select(r => new { Hizmet = r.Hizmet!.Ad, r.Durum, r.Ucret })
            .ToListAsync();

        var rapor = satirlar
            .GroupBy(s => s.Hizmet)
            .Select(g => new HizmetRaporDto(
                g.Key,
                g.Count(),
                g.Count(s => s.Durum == RandevuDurumu.Tamamlandi),
                g.Where(s => s.Durum == RandevuDurumu.Tamamlandi).Sum(s => s.Ucret)))
            .OrderByDescending(r => r.Ciro)
            .ThenByDescending(r => r.RandevuSayisi)
            .ToList();

        return Ok(rapor);
    }
}
