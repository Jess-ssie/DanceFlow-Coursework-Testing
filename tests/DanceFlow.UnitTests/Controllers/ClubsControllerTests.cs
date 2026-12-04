using DanceFlow.Web.Controllers;
using DanceFlow.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace DanceFlow.UnitTests.Controllers;

public class ClubsControllerTests
{
    private readonly Mock<IClubService> clubService = new();
    private readonly ClubsController controller;

    public ClubsControllerTests()
    {
        controller = new ClubsController(clubService.Object).WithTempData();
    }

    /// <summary>
    /// Видалений клуб: користувача перенаправляють до списку клубів з повідомленням про успіх.
    /// </summary>
    [Fact]
    public void DeleteConfirmed_Success_RedirectsToIndex()
    {
        // Arrange
        clubService.Setup(s => s.Delete(1)).Returns(OperationResult.Success());

        // Act
        var result = controller.DeleteConfirmed(1);

        // Assert
        Assert.Equal(nameof(ClubsController.Index), Assert.IsType<RedirectToActionResult>(result).ActionName);
        Assert.Equal("Клуб видалено.", controller.TempData["Success"]);
    }

    /// <summary>
    /// Клуб з танцюристами не видаляється: користувач повертається на сторінку клубу з поясненням.
    /// </summary>
    [Fact]
    public void DeleteConfirmed_ClubWithDancers_RedirectsToDetailsWithError()
    {
        // Arrange
        clubService.Setup(s => s.Delete(1))
            .Returns(OperationResult.Fail(string.Empty, "Не можна видалити клуб, у якому є танцюристи (2)."));

        // Act
        var result = controller.DeleteConfirmed(1);

        // Assert
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ClubsController.Details), redirect.ActionName);
        Assert.Equal("Не можна видалити клуб, у якому є танцюристи (2).", controller.TempData["Error"]);
    }

    /// <summary>
    /// Видалення неіснуючого клубу повертає 404.
    /// </summary>
    [Fact]
    public void DeleteConfirmed_MissingClub_ReturnsNotFound()
    {
        // Arrange
        clubService.Setup(s => s.Delete(99)).Returns(OperationResult.NotFound());

        // Act
        var result = controller.DeleteConfirmed(99);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }
}
