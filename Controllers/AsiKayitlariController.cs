using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

// aşı kayıtları hep bir hayvanın altında, yetki de hayvana erişim üzerinden kontrol ediliyor
[Authorize]
public class AsiKayitlariController(ApplicationDbContext db, HayvanServisi hayvanServisi) : Controller
{
    public async Task<IActionResult> Create(int hayvanId)
    {
        var hayvan = await hayvanServisi.HayvanGetir(User, hayvanId);
        if (hayvan == null)
            return NotFound();

        ViewBag.Hayvan = hayvan;
        return View(new AsiKaydi { HayvanId = hayvanId, YapildigiTarih = DateOnly.FromDateTime(DateTime.Today) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("HayvanId,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi asi)
    {
        var hayvan = await hayvanServisi.HayvanGetir(User, asi.HayvanId);
        if (hayvan == null)
            return NotFound();

        TarihleriKontrolEt(asi);
        if (!ModelState.IsValid)
        {
            ViewBag.Hayvan = hayvan;
            return View(asi);
        }

        db.AsiKayitlari.Add(asi);
        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{asi.AsiAdi} aşısı {hayvan.Ad} için kaydedildi.";
        return RedirectToAction("Details", "Hayvanlar", new { id = hayvan.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var asi = await YetkiliAsiGetir(id);
        if (asi == null)
            return NotFound();

        ViewBag.Hayvan = asi.Hayvan;
        return View(asi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi form)
    {
        if (id != form.Id)
            return BadRequest();

        var asi = await YetkiliAsiGetir(id);
        if (asi == null)
            return NotFound();

        // aşının hangi hayvana ait olduğu formdan değiştirilemez
        form.HayvanId = asi.HayvanId;
        TarihleriKontrolEt(form);
        if (!ModelState.IsValid)
        {
            ViewBag.Hayvan = asi.Hayvan;
            return View(form);
        }

        asi.AsiAdi = form.AsiAdi;
        asi.YapildigiTarih = form.YapildigiTarih;
        asi.SonrakiDozTarihi = form.SonrakiDozTarihi;
        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{asi.AsiAdi} aşı kaydı güncellendi.";
        return RedirectToAction("Details", "Hayvanlar", new { id = asi.HayvanId });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var asi = await YetkiliAsiGetir(id);
        if (asi == null)
            return NotFound();

        return View(asi);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var asi = await YetkiliAsiGetir(id);
        if (asi == null)
            return NotFound();

        db.AsiKayitlari.Remove(asi);
        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{asi.AsiAdi} aşı kaydı silindi.";
        return RedirectToAction("Details", "Hayvanlar", new { id = asi.HayvanId });
    }

    // kayıt varsa ama kullanıcının o hayvana erişimi yoksa da null dönüyor
    private async Task<AsiKaydi?> YetkiliAsiGetir(int id)
    {
        var asi = await db.AsiKayitlari.Include(a => a.Hayvan).FirstOrDefaultAsync(a => a.Id == id);
        if (asi == null || !await hayvanServisi.ErisebilirMi(User, asi.HayvanId))
            return null;

        return asi;
    }

    private void TarihleriKontrolEt(AsiKaydi asi)
    {
        if (asi.YapildigiTarih > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(AsiKaydi.YapildigiTarih), "Yapıldığı tarih bugünden sonra olamaz.");

        if (asi.SonrakiDozTarihi.HasValue && asi.SonrakiDozTarihi <= asi.YapildigiTarih)
            ModelState.AddModelError(nameof(AsiKaydi.SonrakiDozTarihi), "Sonraki doz, yapıldığı tarihten sonra olmalı.");
    }
}
