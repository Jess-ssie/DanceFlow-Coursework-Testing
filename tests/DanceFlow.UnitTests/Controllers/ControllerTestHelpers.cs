using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace DanceFlow.UnitTests.Controllers;

internal static class ControllerTestHelpers
{
    public static T WithTempData<T>(this T controller)
        where T : Controller
    {
        controller.TempData = new TempDataDictionary(
            new DefaultHttpContext(),
            Mock.Of<ITempDataProvider>()
        );
        return controller;
    }
}
