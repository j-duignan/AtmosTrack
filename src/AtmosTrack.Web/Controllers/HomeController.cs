using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using AtmosTrack.Web.Models;

namespace AtmosTrack.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();

    public IActionResult Forecast() => View();

    public IActionResult History() => View();

    public IActionResult Analytics() => View();

    public IActionResult Monitor() => View();

    public IActionResult Map() => View();

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
