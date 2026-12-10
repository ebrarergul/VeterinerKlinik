using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

[Authorize]
public class HayvanlarController(
    ApplicationDbContext db,
    HayvanServisi hayvanServisi,
    UserManager<Kullanici> kullaniciYoneticisi,
    IWebHostEnvironment ortam) : Controller
{
    private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaksimumFotografBoyutu = 2 * 1024 * 1024;

    public async Task<IActionResult> Index()
    {
        var hayvanlar = await hayvanServisi.ErisilebilirHayvanlar(User)
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari)
            .OrderBy(h => h.Ad)
            .ToListAsync();

        return View(hayvanlar);
    }

    public async Task<IActionResult> Details(int id)
    {
        // başka birinin hayvanının id'si yazılırsa servis null döner, sayfa 404 verir
        var hayvan = await hayvanServisi.HayvanGetir(User, id);
        if (hayvan == null)
            return NotFound();

        ViewBag.Randevular = await db.Randevular
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .Where(r => r.HayvanId == id)
            .OrderByDescending(r => r.Baslangic)
            .ToListAsync();

        ViewBag.Duzenleyebilir = hayvanServisi.BilgileriDuzenleyebilir(User, hayvan);
        return View(hayvan);
    }

    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Create()
    {
        await SahipListesiHazirla(null);
        return View(new Hayvan { DogumTarihi = DateOnly.FromDateTime(DateTime.Today.AddYears(-1)) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] Hayvan hayvan, IFormFile? fotograf, string? sahipId)
    {
        if (User.IsInRole(Roller.Admin))
        {
            // admin başka bir üye adına hayvan ekleyebiliyor
            var sahip = string.IsNullOrEmpty(sahipId) ? null : await kullaniciYoneticisi.FindByIdAsync(sahipId);
            if (sahip == null || !await kullaniciYoneticisi.IsInRoleAsync(sahip, Roller.Uye))
                ModelState.AddModelError("sahipId", "Hayvanın sahibini seçin.");
            else
                hayvan.SahipId = sahip.Id;
        }
        else
        {
            hayvan.SahipId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        }

        TarihKontrolEt(hayvan);
        FotografKontrolEt(fotograf);

        if (!ModelState.IsValid)
        {
            await SahipListesiHazirla(sahipId);
            return View(hayvan);
        }

        if (fotograf is { Length: > 0 })
            hayvan.FotografYolu = await FotografKaydet(fotograf);

        db.Hayvanlar.Add(hayvan);
        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{hayvan.Ad} kaydedildi.";
        return RedirectToAction(nameof(Details), new { id = hayvan.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await hayvanServisi.HayvanGetir(User, id);
        if (hayvan == null)
            return NotFound();
        if (!hayvanServisi.BilgileriDuzenleyebilir(User, hayvan))
            return Forbid();

        return View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] Hayvan form, IFormFile? fotograf, bool fotografiKaldir = false)
    {
        if (id != form.Id)
            return BadRequest();

        var hayvan = await hayvanServisi.HayvanGetir(User, id);
        if (hayvan == null)
            return NotFound();
        if (!hayvanServisi.BilgileriDuzenleyebilir(User, hayvan))
            return Forbid();

        TarihKontrolEt(form);
        FotografKontrolEt(fotograf);

        if (!ModelState.IsValid)
        {
            form.FotografYolu = hayvan.FotografYolu;
            return View(form);
        }

        // sahibi formdan değiştirilemesin diye sadece bu alanları kopyalıyorum
        hayvan.Ad = form.Ad;
        hayvan.Tur = form.Tur;
        hayvan.Irk = form.Irk;
        hayvan.DogumTarihi = form.DogumTarihi;
        hayvan.Kilo = form.Kilo;

        if (fotograf is { Length: > 0 })
        {
            FotografSil(hayvan.FotografYolu);
            hayvan.FotografYolu = await FotografKaydet(fotograf);
        }
        else if (fotografiKaldir)
        {
            FotografSil(hayvan.FotografYolu);
            hayvan.FotografYolu = null;
        }

        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{hayvan.Ad} güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await hayvanServisi.HayvanGetir(User, id);
        if (hayvan == null)
            return NotFound();
        if (!hayvanServisi.BilgileriDuzenleyebilir(User, hayvan))
            return Forbid();

        ViewBag.RandevuSayisi = await db.Randevular.CountAsync(r => r.HayvanId == id);
        return View(hayvan);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await hayvanServisi.HayvanGetir(User, id);
        if (hayvan == null)
            return NotFound();
        if (!hayvanServisi.BilgileriDuzenleyebilir(User, hayvan))
            return Forbid();

        // aşı kayıtları ve randevular cascade ile birlikte siliniyor
        FotografSil(hayvan.FotografYolu);
        db.Hayvanlar.Remove(hayvan);
        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    private void TarihKontrolEt(Hayvan hayvan)
    {
        if (hayvan.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(Hayvan.DogumTarihi), "Doğum tarihi bugünden sonra olamaz.");
    }

    private void FotografKontrolEt(IFormFile? fotograf)
    {
        if (fotograf is not { Length: > 0 })
            return;

        var uzanti = Path.GetExtension(fotograf.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
            ModelState.AddModelError("fotograf", "Sadece jpg, png veya webp yükleyebilirsiniz.");
        else if (fotograf.Length > MaksimumFotografBoyutu)
            ModelState.AddModelError("fotograf", "Fotoğraf en fazla 2 MB olabilir.");
    }

    private async Task<string> FotografKaydet(IFormFile fotograf)
    {
        var klasor = Path.Combine(ortam.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(klasor);

        // kullanıcının verdiği dosya adını kullanmıyorum, rastgele ad veriyorum
        var dosyaAdi = $"{Guid.NewGuid():N}{Path.GetExtension(fotograf.FileName).ToLowerInvariant()}";
        await using var akis = System.IO.File.Create(Path.Combine(klasor, dosyaAdi));
        await fotograf.CopyToAsync(akis);

        return $"/uploads/hayvanlar/{dosyaAdi}";
    }

    private void FotografSil(string? yol)
    {
        if (string.IsNullOrEmpty(yol))
            return;

        var tamYol = Path.Combine(ortam.WebRootPath, yol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(tamYol))
            System.IO.File.Delete(tamYol);
    }

    private async Task SahipListesiHazirla(string? seciliId)
    {
        if (!User.IsInRole(Roller.Admin))
            return;

        var uyeler = (await kullaniciYoneticisi.GetUsersInRoleAsync(Roller.Uye))
            .OrderBy(u => u.AdSoyad)
            .Select(u => new { u.Id, Metin = $"{u.AdSoyad} ({u.Email})" });
        ViewBag.Sahipler = new SelectList(uyeler, "Id", "Metin", seciliId);
    }
}
