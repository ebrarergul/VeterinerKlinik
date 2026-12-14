using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;

namespace VeterinerKlinik.Controllers.Api;

[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController(ApplicationDbContext db) : ControllerBase
{
    // GET api/veterinerler
    // GET api/veterinerler?uzmanlik=Cerrahi
    // GET api/veterinerler?hizmetId=3
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(string? uzmanlik, int? hizmetId)
    {
        var sorgu = db.Veterinerler.AsQueryable();

        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Ad.Contains(uzmanlik)));

        if (hizmetId.HasValue)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value));

        var veterinerler = await sorgu
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto(
                v.Id,
                v.AdSoyad,
                v.Telefon,
                v.Klinik!.Ad,
                v.Uzmanliklar.Select(u => u.Ad).ToList(),
                v.Hizmetler.Select(h => h.Ad).ToList()))
            .ToListAsync();

        return Ok(veterinerler);
    }

    // GET api/veterinerler/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var veteriner = await db.Veterinerler
            .Where(v => v.Id == id)
            .Select(v => new VeterinerDto(
                v.Id,
                v.AdSoyad,
                v.Telefon,
                v.Klinik!.Ad,
                v.Uzmanliklar.Select(u => u.Ad).ToList(),
                v.Hizmetler.Select(h => h.Ad).ToList()))
            .FirstOrDefaultAsync();

        if (veteriner == null)
            return NotFound(new { mesaj = $"{id} numaralı veteriner bulunamadı." });

        return Ok(veteriner);
    }
}
