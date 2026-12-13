using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Models.ViewModels;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

[Authorize]
public class RandevularController(
    ApplicationDbContext db,
    RandevuServisi randevuServisi,
    HayvanServisi hayvanServisi) : Controller
{
    public async Task<IActionResult> Index()
    {
        // veteriner ve admin kendi panellerini kullanıyor
        if (User.IsInRole(Roller.Veteriner))
            return RedirectToAction("Index", "VeterinerPanel");
        if (User.IsInRole(Roller.Admin))
            return RedirectToAction(nameof(Yonetim));

        var randevular = await randevuServisi.ErisilebilirRandevular(User)
            .OrderByDescending(r => r.Baslangic)
            .ToListAsync();

        return View(randevular);
    }

    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Create(int? hayvanId)
    {
        var model = new RandevuAlViewModel
        {
            HayvanId = hayvanId,
            Tarih = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        };

        await FormListeleriniHazirla();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Create(RandevuAlViewModel model)
    {
        if (ModelState.IsValid)
        {
            // asıl kontroller serviste, burada sadece sonucu gösteriyorum
            var sonuc = await randevuServisi.RandevuOlustur(User, model.HayvanId!.Value, model.HizmetId!.Value,
                                                            model.VeterinerId!.Value, model.Baslangic!.Value);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = sonuc.Mesaj;
                return User.IsInRole(Roller.Admin)
                    ? RedirectToAction(nameof(Yonetim))
                    : RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
        }

        await FormListeleriniHazirla();
        return View(model);
    }

    // randevu formundaki saat listesi bu adresten json olarak yükleniyor
    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateOnly tarih)
    {
        var saatler = await randevuServisi.UygunSaatleriGetir(hizmetId, tarih);

        var hekimler = await db.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .ToListAsync();

        var sonuc = hekimler
            .OrderBy(v => v.AdSoyad)
            .Select(v => new
            {
                veterinerId = v.Id,
                veterinerAdi = v.AdSoyad,
                uzmanliklar = string.Join(", ", v.Uzmanliklar.Select(u => u.Ad)),
                saatler = saatler
                    .Where(s => s.VeterinerId == v.Id)
                    .Select(s => new { baslangic = s.Baslangic.ToString("yyyy-MM-ddTHH:mm"), etiket = s.Baslangic.ToString("HH:mm") })
            });

        return Json(sonuc);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await randevuServisi.RandevuIptalEt(User, id);
        TempData[sonuc.Basarili ? "Mesaj" : "Hata"] = sonuc.Mesaj;

        return User.IsInRole(Roller.Admin)
            ? RedirectToAction(nameof(Yonetim))
            : RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Yonetim(RandevuDurumu? durum)
    {
        var sorgu = randevuServisi.ErisilebilirRandevular(User);
        if (durum.HasValue)
            sorgu = sorgu.Where(r => r.Durum == durum.Value);

        ViewBag.SeciliDurum = durum;
        ViewBag.BekleyenSayisi = await db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);

        var randevular = await sorgu.OrderByDescending(r => r.Baslangic).ToListAsync();
        return View(randevular);
    }

    // admin tüm randevuları, veteriner sadece kendisininkileri onaylayıp reddedebilir (kontrol serviste)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public async Task<IActionResult> DurumDegistir(int id, RandevuDurumu durum)
    {
        var sonuc = await randevuServisi.DurumDegistir(User, id, durum);
        TempData[sonuc.Basarili ? "Mesaj" : "Hata"] = sonuc.Mesaj;

        return User.IsInRole(Roller.Admin)
            ? RedirectToAction(nameof(Yonetim))
            : RedirectToAction("Index", "VeterinerPanel");
    }

    private async Task FormListeleriniHazirla()
    {
        ViewBag.Hayvanlar = await hayvanServisi.ErisilebilirHayvanlar(User)
            .Include(h => h.Sahip)
            .OrderBy(h => h.Ad)
            .ToListAsync();

        ViewBag.Hizmetler = await db.Hizmetler
            .Where(h => h.Veterinerler.Any())
            .OrderBy(h => h.Ad)
            .ToListAsync();
    }
}
