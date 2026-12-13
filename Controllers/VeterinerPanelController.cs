using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Models.ViewModels;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

[Authorize(Roles = Roller.Veteriner)]
public class VeterinerPanelController(ApplicationDbContext db, RandevuServisi randevuServisi) : Controller
{
    public async Task<IActionResult> Index()
    {
        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var veteriner = await db.Veterinerler
            .Include(v => v.CalismaSaatleri)
            .FirstOrDefaultAsync(v => v.KullaniciId == kullaniciId);

        if (veteriner == null)
        {
            TempData["Hata"] = "Hesabınıza bağlı bir veteriner kaydı bulunamadı, yöneticiyle iletişime geçin.";
            return RedirectToAction("Index", "Home");
        }

        // servis veterinere sadece kendi randevularını veriyor
        var randevular = await randevuServisi.ErisilebilirRandevular(User)
            .Include(r => r.Hayvan).ThenInclude(h => h!.AsiKayitlari)
            .OrderBy(r => r.Baslangic)
            .ToListAsync();

        ViewBag.Veteriner = veteriner;
        return View(randevular);
    }

    public async Task<IActionResult> Muayene(int id)
    {
        var randevu = await randevuServisi.ErisilebilirRandevular(User)
            .Include(r => r.Hayvan).ThenInclude(h => h!.AsiKayitlari)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null)
            return NotFound();

        ViewBag.Randevu = randevu;
        ViewBag.OncekiMuayeneler = await db.Randevular
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .Where(r => r.HayvanId == randevu.HayvanId && r.Id != id && r.Durum == RandevuDurumu.Tamamlandi)
            .OrderByDescending(r => r.Baslangic)
            .Take(5)
            .ToListAsync();

        return View(new MuayeneViewModel { RandevuId = id, MuayeneNotu = randevu.MuayeneNotu ?? string.Empty });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Muayene(MuayeneViewModel model)
    {
        if (!ModelState.IsValid)
            return await Muayene(model.RandevuId);

        // tamamlanmış bir randevunun notu tekrar düzenlenebiliyor
        var sonuc = await randevuServisi.DurumDegistir(User, model.RandevuId, RandevuDurumu.Tamamlandi, model.MuayeneNotu);
        TempData[sonuc.Basarili ? "Mesaj" : "Hata"] = sonuc.Mesaj;

        return sonuc.Basarili
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Muayene), new { id = model.RandevuId });
    }
}
