using System.Diagnostics;
using DanceFlow.Web.Models;
using DanceFlow.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace DanceFlow.Web.Controllers;

public class HomeController(ICompetitionService competitionService, IDancerService dancerService) : Controller
{
    public IActionResult Index()
    {
        ViewData["CompetitionCount"] = competitionService.GetAll().Count;
        ViewData["DancerCount"] = dancerService.GetAll().Count;
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
