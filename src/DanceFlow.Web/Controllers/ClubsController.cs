using DanceFlow.Web.Services;
using DanceFlow.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace DanceFlow.Web.Controllers;

public class ClubsController(IClubService clubService) : Controller
{
    public IActionResult Index() => View(clubService.GetAll());

    public IActionResult Details(int id)
    {
        var club = clubService.GetById(id);
        if (club is null)
        {
            return NotFound();
        }

        return View(new ClubDetailsViewModel { Club = club, Dancers = clubService.GetDancers(id) });
    }

    public IActionResult Create() => View(new ClubFormModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(ClubFormModel form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var result = clubService.Create(form);
        if (!result.Succeeded)
        {
            this.AddErrors(result);
            return View(form);
        }

        TempData["Success"] = "Клуб додано.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Edit(int id)
    {
        var club = clubService.GetById(id);
        if (club is null)
        {
            return NotFound();
        }

        return View(new ClubFormModel { Name = club.Name, City = club.City });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, ClubFormModel form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var result = clubService.Update(id, form);
        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            this.AddErrors(result);
            return View(form);
        }

        TempData["Success"] = "Зміни збережено.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public IActionResult Delete(int id)
    {
        var club = clubService.GetById(id);
        return club is null ? NotFound() : View(club);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        var result = clubService.Delete(id);
        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Message));
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["Success"] = "Клуб видалено.";
        return RedirectToAction(nameof(Index));
    }
}
