using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Data;
using VeterinerKlinik.Mcp;
using VeterinerKlinik.Models;
using VeterinerKlinik.Models.ViewModels;

namespace VeterinerKlinik.Controllers;

public class HesapController(UserManager<Kullanici> kullaniciYoneticisi, SignInManager<Kullanici> girisYoneticisi) : Controller
{
    [HttpGet]
    public IActionResult Kayit()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var kullanici = new Kullanici
        {
            UserName = model.Email,
            Email = model.Email,
            AdSoyad = model.AdSoyad
        };

        var sonuc = await kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            return View(model);
        }

        // siteden kayıt olan herkes üye rolünde başlar, veteriner hesaplarını admin açar
        await kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Uye);
        await girisYoneticisi.SignInAsync(kullanici, isPersistent: false);

        TempData["Mesaj"] = "Kaydınız oluşturuldu, hoş geldiniz!";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        // zaten giriş yapmış biri giriş formunu açarsa form oturuma bağlı kalıp hata veriyor
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(model);

        var sonuc = await girisYoneticisi.PasswordSignInAsync(model.Email, model.Sifre, model.BeniHatirla, lockoutOnFailure: true);

        if (sonuc.Succeeded)
        {
            // sadece kendi sitemizin adresine yönlendir, dışarıdan gelen adrese değil
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            // rolüne göre ilgili panele yönlendir
            var kullanici = await kullaniciYoneticisi.FindByEmailAsync(model.Email);
            if (kullanici != null && await kullaniciYoneticisi.IsInRoleAsync(kullanici, Roller.Admin))
                return RedirectToAction("Index", "Admin");
            if (kullanici != null && await kullaniciYoneticisi.IsInRoleAsync(kullanici, Roller.Veteriner))
                return RedirectToAction("Index", "VeterinerPanel");

            return RedirectToAction("Index", "Home");
        }

        if (sonuc.IsLockedOut)
            ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme yapıldı, hesabınız bir süre kilitlendi.");
        else
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");

        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await girisYoneticisi.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // yapay zeka asistanını (mcp istemcisi) hesaba bağlamak için kişisel anahtar sayfası
    [Authorize]
    public async Task<IActionResult> McpErisimi()
    {
        var kullanici = await kullaniciYoneticisi.GetUserAsync(User);
        ViewBag.AnahtarVar = !string.IsNullOrEmpty(kullanici?.McpAnahtarOzeti);
        ViewBag.McpAdresi = $"{Request.Scheme}://{Request.Host}/mcp";
        return View();
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> McpAnahtariOlustur()
    {
        var kullanici = await kullaniciYoneticisi.GetUserAsync(User);
        if (kullanici == null)
            return Challenge();

        // eski anahtar varsa geçersiz oluyor, yeni anahtar sadece bir kez gösteriliyor
        var anahtar = McpAnahtari.Olustur();
        kullanici.McpAnahtarOzeti = McpAnahtari.Ozetle(anahtar);
        await kullaniciYoneticisi.UpdateAsync(kullanici);

        TempData["YeniAnahtar"] = anahtar;
        return RedirectToAction(nameof(McpErisimi));
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> McpAnahtariSil()
    {
        var kullanici = await kullaniciYoneticisi.GetUserAsync(User);
        if (kullanici == null)
            return Challenge();

        kullanici.McpAnahtarOzeti = null;
        await kullaniciYoneticisi.UpdateAsync(kullanici);

        TempData["Mesaj"] = "MCP anahtarı silindi, bu anahtarla bağlanan asistanlar artık erişemez.";
        return RedirectToAction(nameof(McpErisimi));
    }

    public IActionResult ErisimEngellendi()
    {
        return View();
    }
}
