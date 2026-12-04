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

    private void SetupOpenCompetition(int maxParticipants, int registeredCount)
    {
        competitions.Setup(c => c.GetById(1)).Returns(new Competition
        {
            Id = 1,
            Name = "Kyiv Open",
            Date = Today.AddDays(10),
            Location = "Київ",
            MaxParticipants = maxParticipants
        });
        dancers.Setup(d => d.GetById(2)).Returns(new Dancer { Id = 2, Name = "Олена Коваль", Age = 19, ClubId = 1 });
        registrations.Setup(r => r.Exists(1, 2)).Returns(false);
        registrations.Setup(r => r.CountByCompetitionId(1)).Returns(registeredCount);
    }

    /// <summary>
    /// Якщо кількість учасників уже дорівнює ліміту, реєстрація відхиляється і нічого не зберігається.
    /// </summary>
    [Fact]
    public void Register_CompetitionIsFull_ReturnsErrorAndDoesNotAdd()
    {
        // Arrange
        SetupOpenCompetition(maxParticipants: 2, registeredCount: 2);

        // Act
        var result = service.Register(1, 2);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Contains("ліміту учасників", result.Errors.Single().Message);
        registrations.Verify(r => r.Add(It.IsAny<Registration>()), Times.Never);
    }

    /// <summary>
    /// Якщо залишилося одне вільне місце, танцюриста реєструють саме на обране змагання.
    /// </summary>
    [Fact]
    public void Register_LastFreePlace_AddsRegistration()
    {
        // Arrange
        SetupOpenCompetition(maxParticipants: 2, registeredCount: 1);

        // Act
        var result = service.Register(1, 2);

        // Assert
        Assert.True(result.Succeeded);
        registrations.Verify(r => r.Add(It.Is<Registration>(x => x.CompetitionId == 1 && x.DancerId == 2)), Times.Once);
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
