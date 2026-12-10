using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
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
