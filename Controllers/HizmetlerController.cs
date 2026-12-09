using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class HizmetlerController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var hizmetler = await db.Hizmetler
            .Include(h => h.Klinik)
            .Include(h => h.Veterinerler)
            .OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad)
            .ToListAsync();

        return View(hizmetler);
    }

    public async Task<IActionResult> Details(int id)
    {
        var hizmet = await db.Hizmetler
            .Include(h => h.Klinik)
            .Include(h => h.Veterinerler)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet == null)
            return NotFound();

        ViewBag.RandevuSayisi = await db.Randevular.CountAsync(r => r.HizmetId == id);
        return View(hizmet);
    }

    public async Task<IActionResult> Create()
    {
        await KlinikListesiHazirla();
        return View(new Hizmet { SureDakika = 30 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Aciklama,SureDakika,Ucret,KlinikId")] Hizmet hizmet)
    {
        await KlinikKontrolEt(hizmet.KlinikId);
        if (!ModelState.IsValid)
        {
            await KlinikListesiHazirla(hizmet.KlinikId);
            return View(hizmet);
        }

        db.Hizmetler.Add(hizmet);
        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{hizmet.Ad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();

        await KlinikListesiHazirla(hizmet.KlinikId);
        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret,KlinikId")] Hizmet hizmet)
    {
        if (id != hizmet.Id)
            return BadRequest();

        await KlinikKontrolEt(hizmet.KlinikId);
        if (!ModelState.IsValid)
        {
            await KlinikListesiHazirla(hizmet.KlinikId);
            return View(hizmet);
        }

        if (!await db.Hizmetler.AnyAsync(h => h.Id == id))
            return NotFound();

        // ücret değişse bile eski randevuların ücreti değişmez, randevuda ayrıca tutuluyor
        db.Hizmetler.Update(hizmet);
        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{hizmet.Ad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await db.Hizmetler
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet == null)
            return NotFound();

        ViewBag.RandevuSayisi = await db.Randevular.CountAsync(r => r.HizmetId == id);
        return View(hizmet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();

        if (await db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = $"{hizmet.Ad} silinemedi, bu hizmete ait randevular var.";
            return RedirectToAction(nameof(Index));
        }

        db.Hizmetler.Remove(hizmet);
        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{hizmet.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task KlinikListesiHazirla(int? seciliId = null)
    {
        var klinikler = await db.Klinikler.OrderBy(k => k.Ad).ToListAsync();
        ViewBag.Klinikler = new SelectList(klinikler, "Id", "Ad", seciliId);
    }

    private async Task KlinikKontrolEt(int klinikId)
    {
        if (!await db.Klinikler.AnyAsync(k => k.Id == klinikId))
            ModelState.AddModelError(nameof(Hizmet.KlinikId), "Geçerli bir klinik seçin.");
    }
}
