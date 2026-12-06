using DanceFlow.Web.Controllers;
using DanceFlow.Web.Models;
using DanceFlow.Web.Services;
using DanceFlow.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace DanceFlow.UnitTests.Controllers;

/// <summary>
/// Модульні тести MVC-контролера змагань: сторінка деталей, реєстрація та скасування, помилки форм, 404.
/// </summary>
public class CompetitionsControllerTests
{
    private readonly Mock<ICompetitionService> _competitionServiceMock = new();
    private readonly Mock<IRegistrationService> _registrationServiceMock = new();
    private readonly CompetitionsController _controller;

    public CompetitionsControllerTests()
    {
        _controller = new CompetitionsController(
            _competitionServiceMock.Object,
            _registrationServiceMock.Object
        ).WithTempData();
    }

    /// <summary>
    /// Сторінка деталей містить змагання, його учасників і танцюристів, доступних для реєстрації.
    /// </summary>
    [Fact]
    public void Details_ExistingCompetition_ReturnsDetailsModel()
    {
        // Arrange
        _competitionServiceMock
            .Setup(s => s.GetById(1))
            .Returns(new Competition { Id = 1, Name = "Kyiv Open" });
        _registrationServiceMock.Setup(s => s.GetParticipants(1)).Returns([new Dancer { Id = 2 }]);
        _registrationServiceMock
            .Setup(s => s.GetAvailableDancers(1))
            .Returns([new Dancer { Id = 3 }, new Dancer { Id = 4 }]);

        // Act
        var result = _controller.Details(1);

        // Assert
        var model = Assert.IsType<CompetitionDetailsViewModel>(
            Assert.IsType<ViewResult>(result).Model
        );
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
        _registrationServiceMock.Setup(s => s.Register(1, 2)).Returns(OperationResult.Success());

        // Act
        var result = _controller.Register(1, 2);

        // Assert
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CompetitionsController.Details), redirect.ActionName);
        Assert.Equal(1, redirect.RouteValues!["id"]);
        Assert.Equal("Танцюриста зареєстровано.", _controller.TempData["Success"]);
        Assert.Null(_controller.TempData["Error"]);
    }

    /// <summary>
    /// Причина відмови в реєстрації показується користувачу як повідомлення про помилку.
    /// </summary>
    [Fact]
    public void Register_Failure_ShowsErrorMessage()
    {
        // Arrange
        _registrationServiceMock
            .Setup(s => s.Register(1, 2))
            .Returns(OperationResult.Fail(string.Empty, "Досягнуто ліміту учасників (2)."));

        // Act
        _controller.Register(1, 2);

        // Assert
        Assert.Equal("Досягнуто ліміту учасників (2).", _controller.TempData["Error"]);
        Assert.Null(_controller.TempData["Success"]);
    }

    /// <summary>
    /// Спроба скасувати неіснуючу реєстрацію показує повідомлення про помилку.
    /// </summary>
    [Fact]
    public void CancelRegistration_Missing_ShowsError()
    {
        // Arrange
        _registrationServiceMock.Setup(s => s.Cancel(1, 99)).Returns(OperationResult.NotFound());

        // Act
        var result = _controller.CancelRegistration(1, 99);

        // Assert
        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Реєстрацію не знайдено.", _controller.TempData["Error"]);
    }

    /// <summary>
    /// Помилка дати під час створення змагання повертає форму з повідомленням біля поля дати.
    /// </summary>
    [Fact]
    public void Create_Post_DateError_ReturnsFormWithDateError()
    {
        // Arrange
        var form = new CompetitionFormModel
        {
            Name = "Kyiv Open",
            Location = "Київ",
            MaxParticipants = 10,
        };
        _competitionServiceMock
            .Setup(s => s.Create(form))
            .Returns(
                OperationResult.Fail(
                    nameof(CompetitionFormModel.Date),
                    "Змагання потрібно планувати щонайменше за 7 дн. до проведення."
                )
            );

        // Act
        var result = _controller.Create(form);

        // Assert
        Assert.IsType<ViewResult>(result);
        Assert.True(_controller.ModelState.ContainsKey(nameof(CompetitionFormModel.Date)));
    }

    /// <summary>
    /// Видалення неіснуючого змагання повертає 404.
    /// </summary>
    [Fact]
    public void DeleteConfirmed_MissingCompetition_ReturnsNotFound()
    {
        // Arrange
        _competitionServiceMock.Setup(s => s.Delete(99)).Returns(false);

        // Act
        var result = _controller.DeleteConfirmed(99);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }
}
