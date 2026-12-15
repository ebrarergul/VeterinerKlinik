using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

[ApiController]
[Route("api/hayvanlar")]
[Authorize]
public class HayvanlarApiController(HayvanServisi hayvanServisi) : ControllerBase
{
    // GET api/hayvanlar/1/asi-takvimi
    // yapılan, yaklaşan ve geciken aşılar ayrı listelerde
    [HttpGet("{id:int}/asi-takvimi")]
    public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimi(int id)
    {
        var takvim = await hayvanServisi.AsiTakvimiGetir(User, id);
        if (takvim == null)
            return NotFound(new { mesaj = "Hayvan bulunamadı." });

        return Ok(takvim);
    }
}
