using DanceFlow.Web.Services;
using DanceFlow.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DanceFlow.Web.Controllers;

public class DancersController(
    IDancerService dancerService,
    IClubService clubService,
    IRegistrationService registrationService
) : Controller
{
    public IActionResult Index(string? search)
    {
        ViewData["Search"] = search;
        return View(dancerService.Search(search));
    }

    public IActionResult Details(int id)
    {
        var dancer = dancerService.GetById(id);
        if (dancer is null)
        {
            return NotFound();
        }

        return View(
            new DancerDetailsViewModel
            {
                Dancer = dancer,
                Competitions = registrationService.GetCompetitionsOfDancer(id),
            }
        );
    }

    public IActionResult Create()
    {
        LoadClubs();
        return View(new DancerFormModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(DancerFormModel form)
    {
        if (ModelState.IsValid)
        {
            var result = dancerService.Create(form);
            if (result.Succeeded)
            {
                TempData["Success"] = "Танцюриста додано.";
                return RedirectToAction(nameof(Index));
            }

            this.AddErrors(result);
        }

        LoadClubs();
        return View(form);
    }

    public IActionResult Edit(int id)
    {
        var dancer = dancerService.GetById(id);
        if (dancer is null)
        {
            return NotFound();
        }

        LoadClubs();
        return View(
            new DancerFormModel
            {
                Name = dancer.Name,
                Age = dancer.Age,
                ClubId = dancer.ClubId,
            }
        );
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, DancerFormModel form)
    {
        if (ModelState.IsValid)
        {
            var result = dancerService.Update(id, form);
            if (result.IsNotFound)
            {
                return NotFound();
            }

            if (result.Succeeded)
            {
                TempData["Success"] = "Зміни збережено.";
                return RedirectToAction(nameof(Details), new { id });
            }

            this.AddErrors(result);
        }

        LoadClubs();
        return View(form);
    }

    public IActionResult Delete(int id)
    {
        var dancer = dancerService.GetById(id);
        return dancer is null ? NotFound() : View(dancer);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        if (!dancerService.Delete(id))
        {
            return NotFound();
        }

        TempData["Success"] = "Танцюриста видалено.";
        return RedirectToAction(nameof(Index));
    }

    private void LoadClubs()
    {
        ViewData["Clubs"] = clubService
            .GetAll()
            .Select(c => new SelectListItem($"{c.Name} ({c.City})", c.Id.ToString()))
            .ToList();
    }
}
