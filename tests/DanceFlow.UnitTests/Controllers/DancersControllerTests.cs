using DanceFlow.Web.Controllers;
using DanceFlow.Web.Models;
using DanceFlow.Web.Services;
using DanceFlow.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace DanceFlow.UnitTests.Controllers;

public class DancersControllerTests
{
    private readonly Mock<IDancerService> dancerService = new();
    private readonly Mock<IClubService> clubService = new();
    private readonly Mock<IRegistrationService> registrationService = new();
    private readonly DancersController controller;

    public DancersControllerTests()
    {
        clubService.Setup(c => c.GetAll()).Returns([new Club { Id = 1, Name = "Грація", City = "Київ" }]);
        controller = new DancersController(dancerService.Object, clubService.Object, registrationService.Object)
            .WithTempData();
    }

    /// <summary>
    /// Пошуковий запит зі сторінки списку передається в сервіс і повертається у представлення.
    /// </summary>
    [Fact]
    public void Index_WithSearch_PassesQueryToService()
    {
        // Arrange
        dancerService.Setup(s => s.Search("грац")).Returns([new Dancer { Id = 1, Name = "Олена Коваль" }]);

        // Act
        var result = controller.Index("грац");

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        Assert.Single(Assert.IsAssignableFrom<List<Dancer>>(view.Model));
        Assert.Equal("грац", view.ViewData["Search"]);
        dancerService.Verify(s => s.Search("грац"), Times.Once);
    }

    /// <summary>
    /// Сторінка деталей неіснуючого танцюриста повертає 404.
    /// </summary>
    [Fact]
    public void Details_MissingDancer_ReturnsNotFound()
    {
        // Arrange
        dancerService.Setup(s => s.GetById(99)).Returns((Dancer?)null);

        // Act
        var result = controller.Details(99);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    /// <summary>
    /// Після успішного створення користувача перенаправляють до списку з повідомленням про успіх.
    /// </summary>
    [Fact]
    public void Create_Post_Success_RedirectsToIndexWithMessage()
    {
        // Arrange
        var form = new DancerFormModel { Name = "Олена Коваль", Age = 19, ClubId = 1 };
        dancerService.Setup(s => s.Create(form)).Returns(OperationResult.Success());

        // Act
        var result = controller.Create(form);

        // Assert
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(DancersController.Index), redirect.ActionName);
        Assert.Equal("Танцюриста додано.", controller.TempData["Success"]);
    }

    /// <summary>
    /// Помилки сервісу показуються біля відповідних полів форми, а список клубів знову завантажується.
    /// </summary>
    [Fact]
    public void Create_Post_ServiceErrors_ReturnsFormWithFieldErrors()
    {
        // Arrange
        var form = new DancerFormModel { Name = "Олена Коваль", Age = 2, ClubId = 1 };
        dancerService.Setup(s => s.Create(form))
            .Returns(OperationResult.Fail(nameof(DancerFormModel.Age), "Вік має бути від 3 до 110 років."));

        // Act
        var result = controller.Create(form);

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        Assert.Same(form, view.Model);
        Assert.False(controller.ModelState.IsValid);
        Assert.Equal("Вік має бути від 3 до 110 років.", controller.ModelState["Age"]!.Errors.Single().ErrorMessage);
        Assert.NotNull(view.ViewData["Clubs"]);
    }

    /// <summary>
    /// Якщо дані форми не вдалося прочитати (наприклад, вік не число), сервіс не викликається.
    /// </summary>
    [Fact]
    public void Create_Post_InvalidModelState_DoesNotCallService()
    {
        // Arrange
        var form = new DancerFormModel();
        controller.ModelState.AddModelError(nameof(DancerFormModel.Age), "Некоректне значення.");

        // Act
        var result = controller.Create(form);

        // Assert
        Assert.IsType<ViewResult>(result);
        dancerService.Verify(s => s.Create(It.IsAny<DancerFormModel>()), Times.Never);
    }

    /// <summary>
    /// Редагування неіснуючого танцюриста повертає 404.
    /// </summary>
    [Fact]
    public void Edit_Post_MissingDancer_ReturnsNotFound()
    {
        // Arrange
        dancerService.Setup(s => s.Update(99, It.IsAny<DancerFormModel>())).Returns(OperationResult.NotFound());

        // Act
        var result = controller.Edit(99, new DancerFormModel { Name = "А", Age = 10, ClubId = 1 });

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }
}
