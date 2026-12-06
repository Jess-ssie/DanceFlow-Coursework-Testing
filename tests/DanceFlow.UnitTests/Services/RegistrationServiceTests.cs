using DanceFlow.Web.Data.Repositories;
using DanceFlow.Web.Models;
using DanceFlow.Web.Options;
using DanceFlow.Web.Services;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace DanceFlow.UnitTests.Services;

/// <summary>
/// Модульні тести сервісу реєстрації: закриття реєстрації, повторна реєстрація, ліміт учасників, одне змагання на день, скасування.
/// </summary>
public class RegistrationServiceTests
{
    private static readonly DateTime Today = new(2026, 12, 1);

    private readonly Mock<IRegistrationRepository> _registrationRepositoryMock = new();
    private readonly Mock<ICompetitionRepository> _competitionRepositoryMock = new();
    private readonly Mock<IDancerRepository> _dancerRepositoryMock = new();
    private readonly RegistrationService _service;

    public RegistrationServiceTests()
    {
        var timeProvider = new FakeTimeProvider(
            new DateTimeOffset(Today.AddHours(12), TimeSpan.Zero)
        );
        _registrationRepositoryMock
            .Setup(r => r.GetCompetitionIdsByDancerId(It.IsAny<int>()))
            .Returns([]);
        _competitionRepositoryMock.Setup(c => c.GetByIds(It.IsAny<IEnumerable<int>>())).Returns([]);
        var options = Options.Create(
            new CompetitionOptions { RegistrationClosesDaysBeforeCompetition = 3 }
        );
        _service = new RegistrationService(
            _registrationRepositoryMock.Object,
            _competitionRepositoryMock.Object,
            _dancerRepositoryMock.Object,
            options,
            timeProvider
        );
    }

    private void SetupOpenCompetition(
        int maxParticipants = 10,
        int registeredCount = 0,
        int daysFromToday = 10
    )
    {
        _competitionRepositoryMock
            .Setup(c => c.GetById(1))
            .Returns(
                new Competition
                {
                    Id = 1,
                    Name = "Kyiv Open",
                    Date = Today.AddDays(daysFromToday),
                    Location = "Київ",
                    MaxParticipants = maxParticipants,
                }
            );
        _dancerRepositoryMock
            .Setup(d => d.GetById(It.IsInRange(1, 10, Moq.Range.Inclusive)))
            .Returns(
                (int id) =>
                    new Dancer
                    {
                        Id = id,
                        Name = "Танцюрист " + id,
                        Age = 19,
                        ClubId = 1,
                    }
            );
        _registrationRepositoryMock.Setup(r => r.Exists(1, It.IsAny<int>())).Returns(false);
        _registrationRepositoryMock.Setup(r => r.CountByCompetitionId(1)).Returns(registeredCount);
    }

    /// <summary>
    /// Реєстрація відкрита, коли до змагання більше 3 днів (межа 4 дні та значення за нею).
    /// </summary>
    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(30)]
    public void Register_MoreThanThreeDaysBefore_AddsRegistration(int daysFromToday)
    {
        // Arrange
        SetupOpenCompetition(daysFromToday: daysFromToday);

        // Act
        var result = _service.Register(1, 2);

        // Assert
        Assert.True(result.Succeeded);
        _registrationRepositoryMock.Verify(r => r.Add(It.IsAny<Registration>()), Times.Once);
    }

    /// <summary>
    /// За 3 дні й менше до змагання (і після нього) реєстрацію відхиляють.
    /// </summary>
    [Theory]
    [InlineData(3)]
    [InlineData(1)]
    [InlineData(0)]
    [InlineData(-1)]
    public void Register_ThreeDaysOrLessBefore_ReturnsClosedError(int daysFromToday)
    {
        // Arrange
        SetupOpenCompetition(daysFromToday: daysFromToday);

        // Act
        var result = _service.Register(1, 2);

        // Assert
        Assert.Equal(
            "Реєстрація закривається за 3 дн. до початку змагання.",
            Assert.Single(result.Errors).Message
        );
        _registrationRepositoryMock.Verify(r => r.Add(It.IsAny<Registration>()), Times.Never);
    }

    /// <summary>
    /// Повторна реєстрація того самого танцюриста відхиляється ще до перевірки ліміту.
    /// </summary>
    [Fact]
    public void Register_AlreadyRegistered_ReturnsDuplicateError()
    {
        // Arrange
        SetupOpenCompetition();
        _registrationRepositoryMock.Setup(r => r.Exists(1, 2)).Returns(true);

        // Act
        var result = _service.Register(1, 2);

        // Assert
        Assert.Equal(
            "Танцюрист уже зареєстрований на це змагання.",
            Assert.Single(result.Errors).Message
        );
        _registrationRepositoryMock.Verify(
            r => r.CountByCompetitionId(It.IsAny<int>()),
            Times.Never
        );
        _registrationRepositoryMock.Verify(r => r.Add(It.IsAny<Registration>()), Times.Never);
    }

    /// <summary>
    /// Реєстрація неможлива, якщо змагання або танцюриста не існує.
    /// </summary>
    [Theory]
    [InlineData(99, 2)]
    [InlineData(1, 99)]
    public void Register_CompetitionOrDancerMissing_ReturnsNotFoundError(
        int competitionId,
        int dancerId
    )
    {
        // Arrange
        SetupOpenCompetition();

        // Act
        var result = _service.Register(competitionId, dancerId);

        // Assert
        Assert.Equal("Змагання або танцюриста не знайдено.", Assert.Single(result.Errors).Message);
        _registrationRepositoryMock.Verify(
            r => r.Exists(It.IsAny<int>(), It.IsAny<int>()),
            Times.Never
        );
    }

    /// <summary>
    /// Танцюриста не можна зареєструвати, якщо він уже бере участь в іншому змаганні того самого дня.
    /// </summary>
    [Fact]
    public void Register_DancerHasOtherCompetitionSameDay_ReturnsConflictError()
    {
        // Arrange
        SetupOpenCompetition(daysFromToday: 10);
        _registrationRepositoryMock.Setup(r => r.GetCompetitionIdsByDancerId(2)).Returns([5]);
        _competitionRepositoryMock
            .Setup(c => c.GetByIds(It.Is<IEnumerable<int>>(ids => ids.Contains(5))))
            .Returns([
                new Competition
                {
                    Id = 5,
                    Name = "Кубок Лева",
                    Date = Today.AddDays(10),
                    Location = "Львів",
                    MaxParticipants = 10,
                },
            ]);

        // Act
        var result = _service.Register(1, 2);

        // Assert
        Assert.Equal(
            "Танцюрист уже зареєстрований на інше змагання цього дня: «Кубок Лева».",
            Assert.Single(result.Errors).Message
        );
        _registrationRepositoryMock.Verify(r => r.Add(It.IsAny<Registration>()), Times.Never);
    }

    /// <summary>
    /// Участь танцюриста в іншому змаганні наступного дня не заважає реєстрації.
    /// </summary>
    [Fact]
    public void Register_OtherCompetitionOnNextDay_AddsRegistration()
    {
        // Arrange
        SetupOpenCompetition(daysFromToday: 10);
        _registrationRepositoryMock.Setup(r => r.GetCompetitionIdsByDancerId(2)).Returns([5]);
        _competitionRepositoryMock
            .Setup(c => c.GetByIds(It.Is<IEnumerable<int>>(ids => ids.Contains(5))))
            .Returns([
                new Competition
                {
                    Id = 5,
                    Name = "Кубок Лева",
                    Date = Today.AddDays(11),
                    Location = "Львів",
                    MaxParticipants = 10,
                },
            ]);

        // Act
        var result = _service.Register(1, 2);

        // Assert
        Assert.True(result.Succeeded);
        _registrationRepositoryMock.Verify(r => r.Add(It.IsAny<Registration>()), Times.Once);
    }

    /// <summary>
    /// Двох різних танцюристів реєструють як два окремі записи.
    /// </summary>
    [Fact]
    public void Register_TwoDifferentDancers_AddsTwoRegistrations()
    {
        // Arrange
        SetupOpenCompetition();

        // Act
        var first = _service.Register(1, 2);
        var second = _service.Register(1, 3);

        // Assert
        Assert.True(first.Succeeded && second.Succeeded);
        _registrationRepositoryMock.Verify(
            r => r.Add(It.Is<Registration>(x => x.CompetitionId == 1)),
            Times.Exactly(2)
        );
    }

    /// <summary>
    /// Список доступних для реєстрації танцюристів не містить уже зареєстрованих.
    /// </summary>
    [Fact]
    public void GetAvailableDancers_ExcludesRegisteredDancers()
    {
        // Arrange
        _dancerRepositoryMock
            .Setup(d => d.GetAll())
            .Returns([
                new Dancer { Id = 1, Name = "Ігор Петренко" },
                new Dancer { Id = 2, Name = "Олена Коваль" },
                new Dancer { Id = 3, Name = "Марія Бондар" },
            ]);
        _registrationRepositoryMock.Setup(r => r.GetDancerIdsByCompetitionId(1)).Returns([2]);

        // Act
        var available = _service.GetAvailableDancers(1);

        // Assert
        Assert.Equal(2, available.Count);
        Assert.DoesNotContain(available, d => d.Id == 2);
    }

    /// <summary>
    /// Для змагання без реєстрацій список учасників порожній.
    /// </summary>
    [Fact]
    public void GetParticipants_NoRegistrations_ReturnsEmptyList()
    {
        // Arrange
        _registrationRepositoryMock.Setup(r => r.GetDancerIdsByCompetitionId(1)).Returns([]);
        _dancerRepositoryMock
            .Setup(d => d.GetByIds(It.Is<IEnumerable<int>>(ids => !ids.Any())))
            .Returns([]);

        // Act
        var participants = _service.GetParticipants(1);

        // Assert
        Assert.Empty(participants);
        _dancerRepositoryMock.Verify(
            d => d.GetByIds(It.IsAny<IEnumerable<int>>()),
            Times.AtMost(1)
        );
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
        var result = _service.Register(1, 2);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Contains("ліміту учасників", result.Errors.Single().Message);
        _registrationRepositoryMock.Verify(r => r.Add(It.IsAny<Registration>()), Times.Never);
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
        var result = _service.Register(1, 2);

        // Assert
        Assert.True(result.Succeeded);
        _registrationRepositoryMock.Verify(
            r => r.Add(It.Is<Registration>(x => x.CompetitionId == 1 && x.DancerId == 2)),
            Times.Once
        );
    }

    /// <summary>
    /// Скасування наявної реєстрації завершується успішно і видаляє саме обраний зв'язок один раз.
    /// </summary>
    [Fact]
    public void Cancel_ExistingRegistration_DeletesItOnce()
    {
        // Arrange
        _registrationRepositoryMock.Setup(r => r.Delete(1, 2)).Returns(true);

        // Act
        var result = _service.Cancel(1, 2);

        // Assert
        Assert.True(result.Succeeded);
        _registrationRepositoryMock.Verify(r => r.Delete(1, 2), Times.Once);
    }

    /// <summary>
    /// Скасування неіснуючої реєстрації повертає «не знайдено» і не змінює інші реєстрації.
    /// </summary>
    [Fact]
    public void Cancel_MissingRegistration_ReturnsNotFound()
    {
        // Arrange
        _registrationRepositoryMock
            .Setup(r => r.Delete(It.IsAny<int>(), It.IsAny<int>()))
            .Returns(false);

        // Act
        var result = _service.Cancel(1, 99);

        // Assert
        Assert.True(result.IsNotFound);
        Assert.False(result.Succeeded);
        _registrationRepositoryMock.Verify(r => r.Add(It.IsAny<Registration>()), Times.Never);
    }
}
