using DanceFlow.Web.Data.Repositories;
using DanceFlow.Web.Models;
using DanceFlow.Web.Options;
using DanceFlow.Web.Services;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace DanceFlow.UnitTests.Services;

public class RegistrationServiceTests
{
    private static readonly DateTime Today = new(2026, 12, 1);

    private readonly Mock<IRegistrationRepository> registrations = new();
    private readonly Mock<ICompetitionRepository> competitions = new();
    private readonly Mock<IDancerRepository> dancers = new();
    private readonly RegistrationService service;

    public RegistrationServiceTests()
    {
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(Today.AddHours(12), TimeSpan.Zero));
        var options = Options.Create(new CompetitionOptions { RegistrationClosesDaysBeforeCompetition = 3 });
        service = new RegistrationService(
            registrations.Object, competitions.Object, dancers.Object, options, timeProvider);
    }

    /// <summary>
    /// Скасування наявної реєстрації завершується успішно і видаляє саме обраний зв'язок один раз.
    /// </summary>
    [Fact]
    public void Cancel_ExistingRegistration_DeletesItOnce()
    {
        // Arrange
        registrations.Setup(r => r.Delete(1, 2)).Returns(true);

        // Act
        var result = service.Cancel(1, 2);

        // Assert
        Assert.True(result.Succeeded);
        registrations.Verify(r => r.Delete(1, 2), Times.Once);
    }

    /// <summary>
    /// Скасування неіснуючої реєстрації повертає «не знайдено» і не змінює інші реєстрації.
    /// </summary>
    [Fact]
    public void Cancel_MissingRegistration_ReturnsNotFound()
    {
        // Arrange
        registrations.Setup(r => r.Delete(It.IsAny<int>(), It.IsAny<int>())).Returns(false);

        // Act
        var result = service.Cancel(1, 99);

        // Assert
        Assert.True(result.IsNotFound);
        Assert.False(result.Succeeded);
        registrations.Verify(r => r.Add(It.IsAny<Registration>()), Times.Never);
    }
}
