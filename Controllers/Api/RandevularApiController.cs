using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

[ApiController]
[Route("api/randevular")]
public class RandevularApiController(RandevuServisi randevuServisi) : ControllerBase
{
    // GET api/randevular/uygun-hekimler?hizmetId=1&tarih=2026-12-21
    // seçilen gün ve hizmet için boş saati olan hekimler
    [HttpGet("uygun-hekimler")]
    public async Task<ActionResult<List<UygunHekimDto>>> UygunHekimler(int hizmetId, DateOnly tarih)
    {
        if (tarih < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(new { mesaj = "Geçmiş bir tarih için sorgu yapılamaz." });

        var saatler = await randevuServisi.UygunSaatleriGetir(hizmetId, tarih);

        var hekimler = saatler
            .GroupBy(s => new { s.VeterinerId, s.VeterinerAdi })
            .Select(g => new UygunHekimDto(
                g.Key.VeterinerId,
                g.Key.VeterinerAdi,
                g.Select(s => s.Baslangic.ToString("HH:mm")).ToList()))
            .OrderBy(h => h.AdSoyad)
            .ToList();

        return Ok(hekimler);
    }

    // GET api/randevular  (giriş yapan kullanıcının görebildiği randevular)
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<List<RandevuDto>>> Listele(string? durum)
    {
        var sorgu = randevuServisi.ErisilebilirRandevular(User);

        if (!string.IsNullOrEmpty(durum))
        {
            if (!Enum.TryParse<RandevuDurumu>(durum, true, out var secilen))
                return BadRequest(new { mesaj = $"Geçersiz durum: {durum}" });
            sorgu = sorgu.Where(r => r.Durum == secilen);
        }

        var randevular = await sorgu.OrderByDescending(r => r.Baslangic).ToListAsync();
        return Ok(randevular.Select(DtoyaCevir).ToList());
    }

    // GET api/randevular/5
    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await randevuServisi.ErisilebilirRandevular(User).FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
            return NotFound(new { mesaj = "Randevu bulunamadı." });

        return Ok(DtoyaCevir(randevu));
    }

    // POST api/randevular
    [HttpPost]
    [Authorize(Roles = "Uye,Admin")]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto istek)
    {
        // [ApiController] eksik alan varsa buraya gelmeden 400 döndürüyor
        var sonuc = await randevuServisi.RandevuOlustur(User, istek.HayvanId!.Value, istek.HizmetId!.Value,
                                                        istek.VeterinerId!.Value, istek.Baslangic!.Value);
        if (!sonuc.Basarili)
            return BadRequest(new { mesaj = sonuc.Mesaj });

        var randevu = await randevuServisi.ErisilebilirRandevular(User).FirstAsync(r => r.Id == sonuc.Randevu!.Id);
        return CreatedAtAction(nameof(Getir), new { id = randevu.Id }, DtoyaCevir(randevu));
    }

    private static RandevuDto DtoyaCevir(Randevu r) => new(
        r.Id,
        r.Hayvan?.Ad ?? "",
        r.Hizmet?.Ad ?? "",
        r.Veteriner?.AdSoyad ?? "",
        r.Baslangic,
        r.Bitis,
        r.Ucret,
        r.Durum.Metin(),
        r.MuayeneNotu);
}
