using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Models.ViewModels;

namespace VeterinerKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class VeterinerlerController(ApplicationDbContext db, UserManager<Kullanici> kullaniciYoneticisi) : Controller
{
    public async Task<IActionResult> Index()
    {
        var veterinerler = await db.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        return View(veterinerler);
    }

    public async Task<IActionResult> Details(int id)
    {
        var veteriner = await db.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .Include(v => v.CalismaSaatleri)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
            return NotFound();

        return View(veteriner);
    }

    public async Task<IActionResult> Create()
    {
        await FormListeleriniHazirla(null);
        return View(new VeterinerFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormViewModel model)
    {
        // yeni veterinerde giriş hesabı zorunlu, düzenlemede değil
        if (string.IsNullOrWhiteSpace(model.Email))
            ModelState.AddModelError(nameof(model.Email), "Giriş e-postası zorunludur.");
        if (string.IsNullOrWhiteSpace(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Şifre zorunludur.");
        if (!string.IsNullOrWhiteSpace(model.Email) && await kullaniciYoneticisi.FindByEmailAsync(model.Email) != null)
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta ile kayıtlı bir hesap zaten var.");
        await HizmetKlinikKontrolu(model);

        if (!ModelState.IsValid)
        {
            await FormListeleriniHazirla(model);
            return View(model);
        }

        var hesap = new Kullanici
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true,
            AdSoyad = model.AdSoyad
        };

        var sonuc = await kullaniciYoneticisi.CreateAsync(hesap, model.Sifre!);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            await FormListeleriniHazirla(model);
            return View(model);
        }
        await kullaniciYoneticisi.AddToRoleAsync(hesap, Roller.Veteriner);

        var veteriner = new Veteriner
        {
            AdSoyad = model.AdSoyad,
            Telefon = model.Telefon,
            KlinikId = model.KlinikId!.Value,
            KullaniciId = hesap.Id
        };
        await SecimleriUygula(veteriner, model);

        db.Veterinerler.Add(veteriner);
        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{veteriner.AdSoyad} eklendi. Şimdi çalışma saatlerini tanımlayabilirsiniz.";
        return RedirectToAction(nameof(Details), new { id = veteriner.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await db.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
            return NotFound();

        var model = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.AdSoyad,
            Telefon = veteriner.Telefon,
            KlinikId = veteriner.KlinikId,
            Email = veteriner.Kullanici?.Email,
            SeciliUzmanliklar = veteriner.Uzmanliklar.Select(u => u.Id).ToList(),
            SeciliHizmetler = veteriner.Hizmetler.Select(h => h.Id).ToList()
        };

        await FormListeleriniHazirla(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var veteriner = await db.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
            return NotFound();

        // e-posta düzenlemede değiştirilmiyor, formdan geleni dikkate almıyorum
        ModelState.Remove(nameof(model.Email));
        await HizmetKlinikKontrolu(model);

        if (!ModelState.IsValid)
        {
            model.Email = veteriner.Kullanici?.Email;
            await FormListeleriniHazirla(model);
            return View(model);
        }

        veteriner.AdSoyad = model.AdSoyad;
        veteriner.Telefon = model.Telefon;
        veteriner.KlinikId = model.KlinikId!.Value;

        veteriner.Uzmanliklar.Clear();
        veteriner.Hizmetler.Clear();
        await SecimleriUygula(veteriner, model);

        // şifre alanı doluysa admin veterinerin şifresini sıfırlamış oluyor
        if (!string.IsNullOrWhiteSpace(model.Sifre) && veteriner.Kullanici != null)
        {
            var token = await kullaniciYoneticisi.GeneratePasswordResetTokenAsync(veteriner.Kullanici);
            var sonuc = await kullaniciYoneticisi.ResetPasswordAsync(veteriner.Kullanici, token, model.Sifre);
            if (!sonuc.Succeeded)
            {
                foreach (var hata in sonuc.Errors)
                    ModelState.AddModelError(string.Empty, hata.Description);
                model.Email = veteriner.Kullanici.Email;
                await FormListeleriniHazirla(model);
                return View(model);
            }
        }

        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{veteriner.AdSoyad} güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var veteriner = await db.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
            return NotFound();

        ViewBag.RandevuSayisi = await db.Randevular.CountAsync(r => r.VeterinerId == id);
        return View(veteriner);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var veteriner = await db.Veterinerler
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
            return NotFound();

        if (await db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = $"{veteriner.AdSoyad} silinemedi, randevu geçmişi var.";
            return RedirectToAction(nameof(Index));
        }

        var hesap = veteriner.Kullanici;
        db.Veterinerler.Remove(veteriner);
        await db.SaveChangesAsync();

        // veterinerin giriş hesabı da artık kullanılmayacak
        if (hesap != null)
            await kullaniciYoneticisi.DeleteAsync(hesap);

        TempData["Mesaj"] = $"{veteriner.AdSoyad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaatEkle(int veterinerId, DayOfWeek gun, TimeOnly baslangic, TimeOnly bitis)
    {
        var veteriner = await db.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.CalismaSaatleri)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);

        if (veteriner == null)
            return NotFound();

        string? hata = null;
        if (bitis <= baslangic)
            hata = "Bitiş saati başlangıçtan sonra olmalı.";
        else if (baslangic < veteriner.Klinik!.AcilisSaati || bitis > veteriner.Klinik.KapanisSaati)
            hata = $"Çalışma saati klinik saatleri ({veteriner.Klinik.AcilisSaati:HH\\:mm} - {veteriner.Klinik.KapanisSaati:HH\\:mm}) içinde olmalı.";
        else if (veteriner.CalismaSaatleri.Any(c => c.Gun == gun && baslangic < c.Bitis && c.Baslangic < bitis))
            hata = $"{gun.Turkce()} günü için bu saatlerle çakışan bir kayıt zaten var.";

        if (hata != null)
        {
            TempData["Hata"] = hata;
        }
        else
        {
            db.CalismaSaatleri.Add(new CalismaSaati { VeterinerId = veterinerId, Gun = gun, Baslangic = baslangic, Bitis = bitis });
            await db.SaveChangesAsync();
            TempData["Mesaj"] = $"{gun.Turkce()} {baslangic:HH\\:mm} - {bitis:HH\\:mm} eklendi.";
        }

        return RedirectToAction(nameof(Details), new { id = veterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaatSil(int id)
    {
        var saat = await db.CalismaSaatleri.FindAsync(id);
        if (saat == null)
            return NotFound();

        db.CalismaSaatleri.Remove(saat);
        await db.SaveChangesAsync();

        TempData["Mesaj"] = "Çalışma saati silindi.";
        return RedirectToAction(nameof(Details), new { id = saat.VeterinerId });
    }

    // veterinere sadece kendi kliniğinin hizmetleri atanabilir
    private async Task HizmetKlinikKontrolu(VeterinerFormViewModel model)
    {
        if (!model.KlinikId.HasValue || model.SeciliHizmetler.Count == 0)
            return;

        var baskaKlinigin = await db.Hizmetler
            .Where(h => model.SeciliHizmetler.Contains(h.Id) && h.KlinikId != model.KlinikId)
            .Select(h => h.Ad)
            .ToListAsync();

        if (baskaKlinigin.Count > 0)
            ModelState.AddModelError(string.Empty, $"Şu hizmetler seçilen kliniğe ait değil: {string.Join(", ", baskaKlinigin)}.");
    }

    private async Task SecimleriUygula(Veteriner veteriner, VeterinerFormViewModel model)
    {
        var uzmanliklar = await db.Uzmanliklar.Where(u => model.SeciliUzmanliklar.Contains(u.Id)).ToListAsync();
        var hizmetler = await db.Hizmetler.Where(h => model.SeciliHizmetler.Contains(h.Id)).ToListAsync();

        foreach (var u in uzmanliklar)
            veteriner.Uzmanliklar.Add(u);
        foreach (var h in hizmetler)
            veteriner.Hizmetler.Add(h);
    }

    private async Task FormListeleriniHazirla(VeterinerFormViewModel? model)
    {
        ViewBag.Klinikler = new SelectList(await db.Klinikler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad", model?.KlinikId);
        ViewBag.Uzmanliklar = await db.Uzmanliklar.OrderBy(u => u.Ad).ToListAsync();
        ViewBag.Hizmetler = await db.Hizmetler.Include(h => h.Klinik).OrderBy(h => h.Ad).ToListAsync();
    }
}
