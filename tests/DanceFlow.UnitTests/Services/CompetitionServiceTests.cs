using DanceFlow.Web.Data.Repositories;
using DanceFlow.Web.Models;
using DanceFlow.Web.Options;
using DanceFlow.Web.Services;
using DanceFlow.Web.Validators;
using DanceFlow.Web.ViewModels;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace DanceFlow.UnitTests.Services;

public class CompetitionServiceTests
{
    private static readonly DateTime Today = new(2026, 12, 1);

    private readonly Mock<ICompetitionRepository> competitions = new();
    private readonly Mock<IRegistrationRepository> registrations = new();
    private readonly CompetitionService service;

    public CompetitionServiceTests()
    {
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(Today.AddHours(12), TimeSpan.Zero));
        var options = Options.Create(new CompetitionOptions());
        service = new CompetitionService(
            competitions.Object, registrations.Object, new CompetitionFormValidator(), options, timeProvider);
    }

    private void SetupExistingCompetition(int registeredCount)
    {
        competitions.Setup(c => c.GetById(1)).Returns(new Competition
        {
            Id = 1,
            Name = "Kyiv Open",
            Date = Today.AddDays(30),
            Location = "Київ",
            MaxParticipants = 10
        });
        competitions.Setup(c => c.Update(It.IsAny<Competition>())).Returns(true);
        registrations.Setup(r => r.CountByCompetitionId(1)).Returns(registeredCount);
    }

    private static CompetitionFormModel Form(int maxParticipants) => new()
    {
        Name = "Kyiv Open",
        Date = Today.AddDays(30),
        Location = "Київ",
        MaxParticipants = maxParticipants
    };

    /// <summary>
    /// Ліміт учасників не можна зменшити нижче кількості вже зареєстрованих танцюристів.
    /// </summary>
    [Fact]
    public void Update_LimitBelowRegisteredCount_ReturnsErrorAndDoesNotSave()
    {
        // Arrange
        SetupExistingCompetition(registeredCount: 5);

        // Act
        var result = service.Update(1, Form(maxParticipants: 4));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(nameof(CompetitionFormModel.MaxParticipants), result.Errors.Single().Field);
        competitions.Verify(c => c.Update(It.IsAny<Competition>()), Times.Never);
    }

    /// <summary>
    /// Ліміт, що дорівнює кількості зареєстрованих учасників, дозволений (межове значення).
    /// </summary>
    [Fact]
    public void Update_LimitEqualToRegisteredCount_SavesChanges()
    {
        // Arrange
        SetupExistingCompetition(registeredCount: 5);

        // Act
        var result = service.Update(1, Form(maxParticipants: 5));

        // Assert
        Assert.True(result.Succeeded);
        competitions.Verify(c => c.Update(It.Is<Competition>(x => x.Id == 1 && x.MaxParticipants == 5)), Times.Once);
    }
}
