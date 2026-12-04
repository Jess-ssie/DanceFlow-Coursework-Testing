using DanceFlow.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace DanceFlow.Web.Controllers;

public static class ControllerExtensions
{
    public static void AddErrors(this Controller controller, OperationResult result)
    {
        foreach (var error in result.Errors)
        {
            controller.ModelState.AddModelError(error.Field, error.Message);
        }
    }
}
