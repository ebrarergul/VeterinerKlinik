using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class AdminController(
    ApplicationDbContext db,
    RandevuServisi randevuServisi,
    UserManager<Kullanici> kullaniciYoneticisi) : Controller
{
    public async Task<IActionResult> Index()
    {
        var simdi = DateTime.Now;
        var bugun = DateTime.Today;
        var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);

        ViewBag.BekleyenSayisi = await db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor && r.Baslangic > simdi);
        ViewBag.BugunkuSayisi = await db.Randevular.CountAsync(r => r.Baslangic >= bugun && r.Baslangic < bugun.AddDays(1)
                                                                  && (r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Bekliyor));
        ViewBag.HayvanSayisi = await db.Hayvanlar.CountAsync();
        ViewBag.UyeSayisi = (await kullaniciYoneticisi.GetUsersInRoleAsync(Roller.Uye)).Count;

        // sqlite'ta decimal toplamı güvenli olmadığı için ücretleri çekip bellekte topluyorum
        var buAykiUcretler = await db.Randevular
            .Where(r => r.Durum == RandevuDurumu.Tamamlandi && r.Baslangic >= ayBasi && r.Baslangic < ayBasi.AddMonths(1))
            .Select(r => r.Ucret)
            .ToListAsync();
        ViewBag.BuAyCiro = buAykiUcretler.Sum();

        var bekleyenler = await randevuServisi.ErisilebilirRandevular(User)
            .Where(r => r.Durum == RandevuDurumu.Bekliyor && r.Baslangic > simdi)
            .OrderBy(r => r.Baslangic)
            .Take(5)
            .ToListAsync();

        ViewBag.AyBasi = DateOnly.FromDateTime(ayBasi);
        ViewBag.AySonu = DateOnly.FromDateTime(ayBasi.AddMonths(1).AddDays(-1));
        return View(bekleyenler);
    }
}
