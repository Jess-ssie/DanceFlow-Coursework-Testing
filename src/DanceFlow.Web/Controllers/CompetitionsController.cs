using DanceFlow.Web.Services;
using DanceFlow.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace DanceFlow.Web.Controllers;

public class CompetitionsController(
    ICompetitionService competitionService,
    IRegistrationService registrationService
) : Controller
{
    public IActionResult Index(string? search)
    {
        ViewData["Search"] = search;
        return View(competitionService.GetListItems(search));
    }

    public IActionResult Details(int id)
    {
        var competition = competitionService.GetById(id);
        if (competition is null)
        {
            return NotFound();
        }

        var participants = registrationService.GetParticipants(id);
        return View(
            new CompetitionDetailsViewModel
            {
                Competition = competition,
                Participants = participants,
                AvailableDancers = registrationService.GetAvailableDancers(id),
                Status = competitionService.GetRegistrationStatus(competition, participants.Count),
            }
        );
    }

    public IActionResult Create() => View(new CompetitionFormModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(CompetitionFormModel form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var result = competitionService.Create(form);
        if (!result.Succeeded)
        {
            this.AddErrors(result);
            return View(form);
        }

        TempData["Success"] = "Змагання створено.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Edit(int id)
    {
        var competition = competitionService.GetById(id);
        if (competition is null)
        {
            return NotFound();
        }

        return View(
            new CompetitionFormModel
            {
                Name = competition.Name,
                Date = competition.Date,
                Location = competition.Location,
                MaxParticipants = competition.MaxParticipants,
            }
        );
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, CompetitionFormModel form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var result = competitionService.Update(id, form);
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
        var competition = competitionService.GetById(id);
        return competition is null ? NotFound() : View(competition);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        if (!competitionService.Delete(id))
        {
            return NotFound();
        }

        TempData["Success"] = "Змагання видалено.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Register(int id, int dancerId)
    {
        var result = registrationService.Register(id, dancerId);
        if (result.Succeeded)
        {
            TempData["Success"] = "Танцюриста зареєстровано.";
        }
        else
        {
            TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Message));
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CancelRegistration(int id, int dancerId)
    {
        var result = registrationService.Cancel(id, dancerId);
        if (result.Succeeded)
        {
            TempData["Success"] = "Реєстрацію скасовано.";
        }
        else
        {
            TempData["Error"] = "Реєстрацію не знайдено.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
