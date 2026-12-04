using DanceFlow.Web.Controllers;
using DanceFlow.Web.Models;
using DanceFlow.Web.Services;
using DanceFlow.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace DanceFlow.UnitTests.Controllers;

public class CompetitionsControllerTests
{
    private readonly Mock<ICompetitionService> competitionService = new();
    private readonly Mock<IRegistrationService> registrationService = new();
    private readonly CompetitionsController controller;

    public CompetitionsControllerTests()
    {
        controller = new CompetitionsController(competitionService.Object, registrationService.Object).WithTempData();
    }

    /// <summary>
    /// Сторінка деталей містить змагання, його учасників і танцюристів, доступних для реєстрації.
    /// </summary>
    [Fact]
    public void Details_ExistingCompetition_ReturnsDetailsModel()
    {
        // Arrange
        competitionService.Setup(s => s.GetById(1)).Returns(new Competition { Id = 1, Name = "Kyiv Open" });
        registrationService.Setup(s => s.GetParticipants(1)).Returns([new Dancer { Id = 2 }]);
        registrationService.Setup(s => s.GetAvailableDancers(1)).Returns([new Dancer { Id = 3 }, new Dancer { Id = 4 }]);

        // Act
        var result = controller.Details(1);

        // Assert
        var model = Assert.IsType<CompetitionDetailsViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal("Kyiv Open", model.Competition.Name);
        Assert.Single(model.Participants);
        Assert.Equal(2, model.AvailableDancers.Count);
    }

    /// <summary>
    /// Успішна реєстрація повертає на сторінку змагання з повідомленням про успіх.
    /// </summary>
    [Fact]
    public void Register_Success_RedirectsToDetailsWithMessage()
    {
        // Arrange
        registrationService.Setup(s => s.Register(1, 2)).Returns(OperationResult.Success());

        // Act
        var result = controller.Register(1, 2);

        // Assert
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CompetitionsController.Details), redirect.ActionName);
        Assert.Equal(1, redirect.RouteValues!["id"]);
        Assert.Equal("Танцюриста зареєстровано.", controller.TempData["Success"]);
        Assert.Null(controller.TempData["Error"]);
    }

    /// <summary>
    /// Причина відмови в реєстрації показується користувачу як повідомлення про помилку.
    /// </summary>
    [Fact]
    public void Register_Failure_ShowsErrorMessage()
    {
        // Arrange
        registrationService.Setup(s => s.Register(1, 2))
            .Returns(OperationResult.Fail(string.Empty, "Досягнуто ліміту учасників (2)."));

        // Act
        controller.Register(1, 2);

        // Assert
        Assert.Equal("Досягнуто ліміту учасників (2).", controller.TempData["Error"]);
        Assert.Null(controller.TempData["Success"]);
    }

    /// <summary>
    /// Спроба скасувати неіснуючу реєстрацію показує повідомлення про помилку.
    /// </summary>
    [Fact]
    public void CancelRegistration_Missing_ShowsError()
    {
        // Arrange
        registrationService.Setup(s => s.Cancel(1, 99)).Returns(OperationResult.NotFound());

        // Act
        var result = controller.CancelRegistration(1, 99);

        // Assert
        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Реєстрацію не знайдено.", controller.TempData["Error"]);
    }

    /// <summary>
    /// Помилка дати під час створення змагання повертає форму з повідомленням біля поля дати.
    /// </summary>
    [Fact]
    public void Create_Post_DateError_ReturnsFormWithDateError()
    {
        // Arrange
        var form = new CompetitionFormModel { Name = "Kyiv Open", Location = "Київ", MaxParticipants = 10 };
        competitionService.Setup(s => s.Create(form))
            .Returns(OperationResult.Fail(nameof(CompetitionFormModel.Date), "Змагання потрібно планувати щонайменше за 7 дн. до проведення."));

        // Act
        var result = controller.Create(form);

        // Assert
        Assert.IsType<ViewResult>(result);
        Assert.True(controller.ModelState.ContainsKey(nameof(CompetitionFormModel.Date)));
    }

    /// <summary>
    /// Видалення неіснуючого змагання повертає 404.
    /// </summary>
    [Fact]
    public void DeleteConfirmed_MissingCompetition_ReturnsNotFound()
    {
        // Arrange
        competitionService.Setup(s => s.Delete(99)).Returns(false);

        // Act
        var result = controller.DeleteConfirmed(99);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }
}
