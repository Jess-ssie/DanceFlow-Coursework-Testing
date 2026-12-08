using DanceFlow.Web.Controllers;
using DanceFlow.Web.Models;
using DanceFlow.Web.Services;
using DanceFlow.Web.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace DanceFlow.UnitTests.Controllers;

/// <summary>
/// Модульні тести головної сторінки та сторінки «не знайдено».
/// </summary>
public class HomeControllerTests
{
    /// <summary>
    /// Головна сторінка показує три найближчі змагання і кількість записів у кожному розділі.
    /// </summary>
    [Fact]
    public void Index_ShowsUpcomingCompetitionsAndCounts()
    {
        // Arrange
        var competitionService = new Mock<ICompetitionService>();
        var dancerService = new Mock<IDancerService>();
        var clubService = new Mock<IClubService>();
        competitionService.Setup(s => s.GetAll()).Returns([new Competition(), new Competition()]);
        competitionService
            .Setup(s => s.GetUpcoming(3))
            .Returns([
                new CompetitionListItem
                {
                    Competition = new Competition { Name = "Kyiv Open" },
                    RegisteredCount = 0,
                    Status = RegistrationStatus.Open,
                },
            ]);
        dancerService.Setup(s => s.GetAll()).Returns([new Dancer()]);
        clubService.Setup(s => s.GetAll()).Returns([]);
        var controller = new HomeController(
            competitionService.Object,
            dancerService.Object,
            clubService.Object
        );

        // Act
        var result = controller.Index();

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        Assert.Single(Assert.IsAssignableFrom<List<CompetitionListItem>>(view.Model));
        Assert.Equal(2, view.ViewData["CompetitionCount"]);
        Assert.Equal(1, view.ViewData["DancerCount"]);
        Assert.Equal(0, view.ViewData["ClubCount"]);
        competitionService.Verify(s => s.GetUpcoming(HomeController.UpcomingCount), Times.Once);
    }

    /// <summary>
    /// Для коду 404, а також для відсутнього чи некоректного коду показується сторінка «Сторінку не знайдено» з кодом відповіді 404.
    /// </summary>
    [Theory]
    [InlineData(404)]
    [InlineData(0)]
    public void StatusPage_NotFoundOrInvalidCode_ReturnsPageNotFoundViewWith404(int code)
    {
        // Arrange
        var controller = CreateControllerWithHttpContext();

        // Act
        var result = controller.StatusPage(code);

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("PageNotFound", view.ViewName);
        Assert.Equal(StatusCodes.Status404NotFound, controller.Response.StatusCode);
    }

    /// <summary>
    /// Для інших кодів помилок показується загальна сторінка помилки, а початковий код відповіді зберігається, а не замінюється на 404.
    /// </summary>
    [Theory]
    [InlineData(400)]
    [InlineData(500)]
    public void StatusPage_OtherErrorCode_KeepsOriginalStatusCode(int code)
    {
        // Arrange
        var controller = CreateControllerWithHttpContext();

        // Act
        var result = controller.StatusPage(code);

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("StatusPage", view.ViewName);
        Assert.Equal(code, view.Model);
        Assert.Equal(code, controller.Response.StatusCode);
    }

    private static HomeController CreateControllerWithHttpContext() =>
        new(Mock.Of<ICompetitionService>(), Mock.Of<IDancerService>(), Mock.Of<IClubService>())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };
}
