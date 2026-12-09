using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class KliniklerController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var klinikler = await db.Klinikler
            .Include(k => k.Hizmetler)
            .Include(k => k.Veterinerler)
            .OrderBy(k => k.Ad)
            .ToListAsync();

        return View(klinikler);
    }

    public async Task<IActionResult> Details(int id)
    {
        var klinik = await db.Klinikler
            .Include(k => k.Hizmetler)
            .Include(k => k.Veterinerler)
            .FirstOrDefaultAsync(k => k.Id == id);

        if (klinik == null)
            return NotFound();

        return View(klinik);
    }

    public IActionResult Create()
    {
        return View(new Klinik());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
    {
        SaatleriKontrolEt(klinik);
        if (!ModelState.IsValid)
            return View(klinik);

        db.Klinikler.Add(klinik);
        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{klinik.Ad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var klinik = await db.Klinikler.FindAsync(id);
        if (klinik == null)
            return NotFound();

        return View(klinik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
    {
        if (id != klinik.Id)
            return BadRequest();

        SaatleriKontrolEt(klinik);
        if (!ModelState.IsValid)
            return View(klinik);

        if (!await db.Klinikler.AnyAsync(k => k.Id == id))
            return NotFound();

        db.Klinikler.Update(klinik);
        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{klinik.Ad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var klinik = await db.Klinikler
            .Include(k => k.Hizmetler)
            .Include(k => k.Veterinerler)
            .FirstOrDefaultAsync(k => k.Id == id);

        if (klinik == null)
            return NotFound();

        return View(klinik);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var klinik = await db.Klinikler.FindAsync(id);
        if (klinik == null)
            return NotFound();

        // ilişkili kayıt varken silmeye izin vermiyorum, önce onların taşınması/silinmesi lazım
        var bagliKayitVar = await db.Hizmetler.AnyAsync(h => h.KlinikId == id)
                         || await db.Veterinerler.AnyAsync(v => v.KlinikId == id);
        if (bagliKayitVar)
        {
            TempData["Hata"] = $"{klinik.Ad} silinemedi, bu kliniğe bağlı hizmet veya veteriner var.";
            return RedirectToAction(nameof(Index));
        }

        db.Klinikler.Remove(klinik);
        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{klinik.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    private void SaatleriKontrolEt(Klinik klinik)
    {
        if (klinik.KapanisSaati <= klinik.AcilisSaati)
            ModelState.AddModelError(nameof(Klinik.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalı.");
    }
}
