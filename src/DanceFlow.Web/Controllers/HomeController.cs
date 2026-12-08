using System.Diagnostics;
using DanceFlow.Web.Models;
using DanceFlow.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace DanceFlow.Web.Controllers;

public class HomeController(
    ICompetitionService competitionService,
    IDancerService dancerService,
    IClubService clubService
) : Controller
{
    public const int UpcomingCount = 3;

    public IActionResult Index()
    {
        ViewData["CompetitionCount"] = competitionService.GetAll().Count;
        ViewData["DancerCount"] = dancerService.GetAll().Count;
        ViewData["ClubCount"] = clubService.GetAll().Count;
        return View(competitionService.GetUpcoming(UpcomingCount));
    }

    public IActionResult StatusPage(int code)
    {
        if (code is < 400 or > 599 or StatusCodes.Status404NotFound)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("PageNotFound");
        }

        Response.StatusCode = code;
        return View("StatusPage", code);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(
            new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier }
        );
}
