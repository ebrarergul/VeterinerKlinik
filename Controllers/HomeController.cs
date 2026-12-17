using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Models.ViewModels;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

public class HomeController(
    ApplicationDbContext db,
    HayvanServisi hayvanServisi,
    RandevuServisi randevuServisi) : Controller
{
    public async Task<IActionResult> Index()
    {
        var model = new AnaSayfaViewModel
        {
            Hizmetler = await db.Hizmetler
                .Where(h => h.Veterinerler.Any())
                .ToListAsync()
        };
        // ücrete göre sıralamayı bellekte yapıyorum, sqlite decimal sıralamada sorun çıkarabiliyor
        model.Hizmetler = model.Hizmetler.OrderBy(h => h.Ucret).ToList();
        model.VeterinerSayisi = await db.Veterinerler.CountAsync();

        if (User.IsInRole(Roller.Uye))
        {
            var simdi = DateTime.Now;
            var aktifRandevular = randevuServisi.ErisilebilirRandevular(User)
                .Where(r => r.Baslangic > simdi
                         && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi));

            model.YaklasanRandevuSayisi = await aktifRandevular.CountAsync();
            model.SiradakiRandevu = await aktifRandevular.OrderBy(r => r.Baslangic).FirstOrDefaultAsync();

            var hayvanlar = await hayvanServisi.ErisilebilirHayvanlar(User)
                .Include(h => h.AsiKayitlari)
                .ToListAsync();
            model.HayvanSayisi = hayvanlar.Count;

            // gecikmiş olanlar ve önümüzdeki 45 gün içindeki dozlar
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            model.AsiHatirlatmalari = hayvanlar
                .SelectMany(h => h.AsiKayitlari
                    .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value <= bugun.AddDays(45))
                    .Select(a => new AsiHatirlatma(h.Id, h.Ad, h.TurEmojisi(), a.AsiAdi, a.SonrakiDozTarihi!.Value,
                                                   a.SonrakiDozTarihi.Value.DayNumber - bugun.DayNumber)))
                .OrderBy(a => a.Tarih)
                .ToList();
        }

        return View(model);
    }

    // 404 gibi hatalarda tarayıcı boş sayfa göstermesin diye bu sayfaya yönlendiriliyor
    [Route("Home/Durum/{kod:int}")]
    public IActionResult Durum(int kod)
    {
        return View(kod);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
