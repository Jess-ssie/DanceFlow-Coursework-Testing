using DanceFlow.Web.Services;
using DanceFlow.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace DanceFlow.Web.Controllers;

public class DancersController(IDancerService dancerService, IRegistrationService registrationService) : Controller
{
    public IActionResult Index() => View(dancerService.GetAll());

    public IActionResult Details(int id)
    {
        var dancer = dancerService.GetById(id);
        if (dancer is null)
        {
            return NotFound();
        }

        return View(new DancerDetailsViewModel
        {
            Dancer = dancer,
            Competitions = registrationService.GetCompetitionsOfDancer(id)
        });
    }

    public IActionResult Create() => View(new DancerFormModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(DancerFormModel form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var result = dancerService.Create(form);
        if (!result.Succeeded)
        {
            this.AddErrors(result);
            return View(form);
        }

        TempData["Success"] = "Танцюриста додано.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Edit(int id)
    {
        var dancer = dancerService.GetById(id);
        if (dancer is null)
        {
            return NotFound();
        }

        return View(new DancerFormModel { Name = dancer.Name, Age = dancer.Age, Club = dancer.Club });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, DancerFormModel form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var result = dancerService.Update(id, form);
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
}
