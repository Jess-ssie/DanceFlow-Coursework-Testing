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

/// <summary>
/// Модульні тести сервісу змагань: правила дати, унікальність, ліміт учасників, зміна дати, пошук і найближчі змагання.
/// </summary>
public class CompetitionServiceTests
{
    private static readonly DateTime Today = new(2026, 12, 1);

    private readonly Mock<ICompetitionRepository> _competitionRepositoryMock = new();
    private readonly Mock<IRegistrationRepository> _registrationRepositoryMock = new();
    private readonly CompetitionService _service;

    public CompetitionServiceTests()
    {
        _competitionRepositoryMock.Setup(c => c.GetAll()).Returns([]);
        _competitionRepositoryMock.Setup(c => c.GetByIds(It.IsAny<IEnumerable<int>>())).Returns([]);
        _registrationRepositoryMock
            .Setup(r => r.GetDancerIdsByCompetitionId(It.IsAny<int>()))
            .Returns([]);
        _registrationRepositoryMock
            .Setup(r => r.GetCompetitionIdsByDancerId(It.IsAny<int>()))
            .Returns([]);
        _service = CreateService(new CompetitionOptions());
    }

    private CompetitionService CreateService(CompetitionOptions settings)
    {
        var timeProvider = new FakeTimeProvider(
            new DateTimeOffset(Today.AddHours(12), TimeSpan.Zero)
        );
        return new CompetitionService(
            _competitionRepositoryMock.Object,
            _registrationRepositoryMock.Object,
            new CompetitionFormValidator(),
            Options.Create(settings),
            timeProvider
        );
    }

    private void SetupExistingCompetition(int registeredCount = 0, int daysFromToday = 30)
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
                    MaxParticipants = 10,
                }
            );
        _competitionRepositoryMock.Setup(c => c.Update(It.IsAny<Competition>())).Returns(true);
        _registrationRepositoryMock.Setup(r => r.CountByCompetitionId(1)).Returns(registeredCount);
    }

    private static CompetitionFormModel Form(
        int daysFromToday = 30,
        int maxParticipants = 10,
        string name = "Kyiv Open"
    ) =>
        new()
        {
            Name = name,
            Date = Today.AddDays(daysFromToday),
            Location = "Київ",
            MaxParticipants = maxParticipants,
        };

    /// <summary>
    /// Змагання, заплановане щонайменше за 7 днів, створюється (межа 7 і значення за нею).
    /// </summary>
    [Theory]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(365)]
    public void Create_DateAtLeastSevenDaysAhead_AddsCompetition(int daysFromToday)
    {
        // Arrange
        var form = Form(daysFromToday);

        // Act
        var result = _service.Create(form);

        // Assert
        Assert.True(result.Succeeded);
        _competitionRepositoryMock.Verify(
            c => c.Add(It.Is<Competition>(x => x.Date == Today.AddDays(daysFromToday))),
            Times.Once
        );
    }

    /// <summary>
    /// Змагання, заплановане менше ніж за 7 днів, відхиляється з помилкою поля дати.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(6)]
    public void Create_DateLessThanSevenDaysAhead_ReturnsDateError(int daysFromToday)
    {
        // Arrange
        var form = Form(daysFromToday);

        // Act
        var result = _service.Create(form);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(nameof(CompetitionFormModel.Date), error.Field);
        Assert.Contains("щонайменше за 7 дн.", error.Message);
        _competitionRepositoryMock.Verify(c => c.Add(It.IsAny<Competition>()), Times.Never);
    }

    /// <summary>
    /// Змагання з датою в минулому заборонене за налаштуваннями за замовчуванням.
    /// </summary>
    [Fact]
    public void Create_PastDate_ReturnsPastDateError()
    {
        // Arrange
        var form = Form(daysFromToday: -1);

        // Act
        var result = _service.Create(form);

        // Assert
        Assert.Equal(
            "Створювати змагання з датою в минулому заборонено.",
            Assert.Single(result.Errors).Message
        );
    }

    /// <summary>
    /// Якщо в налаштуваннях дозволено минулі дати, змагання в минулому створюється.
    /// </summary>
    [Fact]
    public void Create_PastDateWhenAllowedBySettings_AddsCompetition()
    {
        // Arrange
        var permissiveService = CreateService(
            new CompetitionOptions { AllowPastCompetitions = true }
        );

        // Act
        var result = permissiveService.Create(Form(daysFromToday: -10));

        // Assert
        Assert.True(result.Succeeded);
    }

    /// <summary>
    /// Мінімальний термін планування береться з налаштувань, а не задається в коді.
    /// </summary>
    [Fact]
    public void Create_CustomMinimumAdvanceDays_UsesSettings()
    {
        // Arrange
        var strictService = CreateService(
            new CompetitionOptions { MinCompetitionAdvanceDays = 14 }
        );

        // Act
        var result = strictService.Create(Form(daysFromToday: 13));

        // Assert
        Assert.Contains("щонайменше за 14 дн.", Assert.Single(result.Errors).Message);
    }

    /// <summary>
    /// Некоректна форма не доходить до перевірки дати та збереження.
    /// </summary>
    [Fact]
    public void Create_InvalidForm_DoesNotAddCompetition()
    {
        // Arrange
        var form = Form(name: "");

        // Act
        var result = _service.Create(form);

        // Assert
        Assert.False(result.Succeeded);
        _competitionRepositoryMock.Verify(c => c.Add(It.IsAny<Competition>()), Times.Never);
    }

    /// <summary>
    /// Якщо дату не змінено, змагання можна редагувати навіть тоді, коли воно вже ближче ніж за 7 днів.
    /// </summary>
    [Fact]
    public void Update_DateNotChanged_AllowsEditingSoonCompetition()
    {
        // Arrange
        SetupExistingCompetition(daysFromToday: 2);

        // Act
        var result = _service.Update(1, Form(daysFromToday: 2, name: "Kyiv Open 2026"));

        // Assert
        Assert.True(result.Succeeded);
        _competitionRepositoryMock.Verify(
            c => c.Update(It.Is<Competition>(x => x.Name == "Kyiv Open 2026")),
            Times.Once
        );
    }

    /// <summary>
    /// Зміну дати на занадто близьку відхиляють, і змагання не оновлюється.
    /// </summary>
    [Fact]
    public void Update_DateChangedToTooSoon_ReturnsDateError()
    {
        // Arrange
        SetupExistingCompetition(daysFromToday: 30);

        // Act
        var result = _service.Update(1, Form(daysFromToday: 3));

        // Assert
        Assert.Equal(nameof(CompetitionFormModel.Date), Assert.Single(result.Errors).Field);
        _competitionRepositoryMock.Verify(c => c.Update(It.IsAny<Competition>()), Times.Never);
    }

    /// <summary>
    /// Редагування неіснуючого змагання повертає «не знайдено» без підрахунку учасників.
    /// </summary>
    [Fact]
    public void Update_MissingCompetition_ReturnsNotFound()
    {
        // Arrange
        _competitionRepositoryMock
            .Setup(c => c.GetById(It.IsAny<int>()))
            .Returns((Competition?)null);

        // Act
        var result = _service.Update(99, Form());

        // Assert
        Assert.True(result.IsNotFound);
        _registrationRepositoryMock.Verify(
            r => r.CountByCompetitionId(It.IsAny<int>()),
            Times.Never
        );
    }

    /// <summary>
    /// Ліміт учасників не можна зменшити нижче кількості вже зареєстрованих танцюристів.
    /// </summary>
    [Fact]
    public void Update_LimitBelowRegisteredCount_ReturnsErrorAndDoesNotSave()
    {
        // Arrange
        SetupExistingCompetition(registeredCount: 5);

        // Act
        var result = _service.Update(1, Form(maxParticipants: 4));

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(nameof(CompetitionFormModel.MaxParticipants), result.Errors.Single().Field);
        _competitionRepositoryMock.Verify(c => c.Update(It.IsAny<Competition>()), Times.Never);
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
        var result = _service.Update(1, Form(maxParticipants: 5));

        // Assert
        Assert.True(result.Succeeded);
        _competitionRepositoryMock.Verify(
            c => c.Update(It.Is<Competition>(x => x.Id == 1 && x.MaxParticipants == 5)),
            Times.Once
        );
    }

    /// <summary>
    /// Змагання з такою самою назвою на ту саму дату вважається дублікатом незалежно від регістру та пробілів.
    /// </summary>
    [Theory]
    [InlineData("Kyiv Open")]
    [InlineData("kyiv open")]
    [InlineData("  KYIV OPEN ")]
    public void Create_SameNameAndDate_ReturnsDuplicateError(string name)
    {
        // Arrange
        _competitionRepositoryMock
            .Setup(c => c.GetAll())
            .Returns([
                new Competition
                {
                    Id = 1,
                    Name = "Kyiv Open",
                    Date = Today.AddDays(30),
                    Location = "Київ",
                    MaxParticipants = 10,
                },
            ]);

        // Act
        var result = _service.Create(Form(daysFromToday: 30, name: name));

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(nameof(CompetitionFormModel.Name), error.Field);
        Assert.Equal("Змагання з такою назвою на цю дату вже існує.", error.Message);
        _competitionRepositoryMock.Verify(c => c.Add(It.IsAny<Competition>()), Times.Never);
    }

    /// <summary>
    /// Змагання з тією самою назвою в іншу дату (наприклад, наступного року) дозволене.
    /// </summary>
    [Fact]
    public void Create_SameNameOnOtherDate_AddsCompetition()
    {
        // Arrange
        _competitionRepositoryMock
            .Setup(c => c.GetAll())
            .Returns([
                new Competition
                {
                    Id = 1,
                    Name = "Kyiv Open",
                    Date = Today.AddDays(30),
                    Location = "Київ",
                    MaxParticipants = 10,
                },
            ]);

        // Act
        var result = _service.Create(Form(daysFromToday: 31));

        // Assert
        Assert.True(result.Succeeded);
        _competitionRepositoryMock.Verify(c => c.Add(It.IsAny<Competition>()), Times.Once);
    }

    /// <summary>
    /// Перейменування змагання на назву іншого змагання з тією самою датою відхиляється.
    /// </summary>
    [Fact]
    public void Update_RenameToOtherCompetitionOnSameDate_ReturnsDuplicateError()
    {
        // Arrange
        SetupExistingCompetition();
        _competitionRepositoryMock
            .Setup(c => c.GetAll())
            .Returns([
                new Competition
                {
                    Id = 1,
                    Name = "Kyiv Open",
                    Date = Today.AddDays(30),
                    Location = "Київ",
                    MaxParticipants = 10,
                },
                new Competition
                {
                    Id = 2,
                    Name = "Кубок Лева",
                    Date = Today.AddDays(30),
                    Location = "Львів",
                    MaxParticipants = 10,
                },
            ]);

        // Act
        var result = _service.Update(1, Form(name: "Кубок Лева"));

        // Assert
        Assert.Equal(
            "Змагання з такою назвою на цю дату вже існує.",
            Assert.Single(result.Errors).Message
        );
        _competitionRepositoryMock.Verify(c => c.Update(It.IsAny<Competition>()), Times.Never);
    }

    /// <summary>
    /// Збереження змагання без зміни назви й дати не вважається дублікатом самого себе.
    /// </summary>
    [Fact]
    public void Update_KeepOwnNameAndDate_IsNotDuplicate()
    {
        // Arrange
        SetupExistingCompetition();
        _competitionRepositoryMock
            .Setup(c => c.GetAll())
            .Returns([
                new Competition
                {
                    Id = 1,
                    Name = "Kyiv Open",
                    Date = Today.AddDays(30),
                    Location = "Київ",
                    MaxParticipants = 10,
                },
            ]);

        // Act
        var result = _service.Update(1, Form());

        // Assert
        Assert.True(result.Succeeded);
    }

    private void SetupParticipantWithOtherCompetition(int otherCompetitionDaysFromToday)
    {
        _registrationRepositoryMock.Setup(r => r.GetDancerIdsByCompetitionId(1)).Returns([7]);
        _registrationRepositoryMock.Setup(r => r.GetCompetitionIdsByDancerId(7)).Returns([1, 9]);
        _competitionRepositoryMock
            .Setup(c => c.GetByIds(It.IsAny<IEnumerable<int>>()))
            .Returns([
                new Competition
                {
                    Id = 1,
                    Name = "Kyiv Open",
                    Date = Today.AddDays(30),
                    Location = "Київ",
                    MaxParticipants = 10,
                },
                new Competition
                {
                    Id = 9,
                    Name = "Кубок Лева",
                    Date = Today.AddDays(otherCompetitionDaysFromToday),
                    Location = "Львів",
                    MaxParticipants = 10,
                },
            ]);
    }

    /// <summary>
    /// Дату змагання не можна перенести на день, коли його учасник уже зареєстрований на інше змагання.
    /// </summary>
    [Fact]
    public void Update_DateMovedToDayWhenParticipantIsBusy_ReturnsDateError()
    {
        // Arrange
        SetupExistingCompetition(daysFromToday: 30);
        SetupParticipantWithOtherCompetition(otherCompetitionDaysFromToday: 40);

        // Act
        var result = _service.Update(1, Form(daysFromToday: 40));

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(nameof(CompetitionFormModel.Date), error.Field);
        Assert.Equal(
            "Неможливо змінити дату: учасники вже зареєстровані на інші змагання цього дня (1).",
            error.Message
        );
        _competitionRepositoryMock.Verify(c => c.Update(It.IsAny<Competition>()), Times.Never);
    }

    /// <summary>
    /// Дату змагання можна перенести, якщо в учасників немає інших змагань на новий день.
    /// </summary>
    [Fact]
    public void Update_DateMovedToFreeDay_SavesChanges()
    {
        // Arrange
        SetupExistingCompetition(daysFromToday: 30);
        SetupParticipantWithOtherCompetition(otherCompetitionDaysFromToday: 45);

        // Act
        var result = _service.Update(1, Form(daysFromToday: 40));

        // Assert
        Assert.True(result.Succeeded);
    }

    /// <summary>
    /// Якщо дату не змінено, зайнятість учасників в інші дні не перевіряється.
    /// </summary>
    [Fact]
    public void Update_DateNotChanged_DoesNotCheckParticipantsSchedule()
    {
        // Arrange
        SetupExistingCompetition(daysFromToday: 30);

        // Act
        var result = _service.Update(1, Form(daysFromToday: 30, name: "Kyiv Open 2026"));

        // Assert
        Assert.True(result.Succeeded);
        _registrationRepositoryMock.Verify(
            r => r.GetDancerIdsByCompetitionId(It.IsAny<int>()),
            Times.Never
        );
    }

    /// <summary>
    /// Серед найближчих змагань немає минулих, вони впорядковані за датою, і їх не більше заданої кількості.
    /// </summary>
    [Fact]
    public void GetUpcoming_ReturnsNearestFutureCompetitionsInOrder()
    {
        // Arrange
        _competitionRepositoryMock
            .Setup(c => c.GetAll())
            .Returns([
                new Competition
                {
                    Id = 1,
                    Name = "Минуле",
                    Date = Today.AddDays(-2),
                    MaxParticipants = 10,
                },
                new Competition
                {
                    Id = 2,
                    Name = "Через місяць",
                    Date = Today.AddDays(30),
                    MaxParticipants = 10,
                },
                new Competition
                {
                    Id = 3,
                    Name = "Сьогодні",
                    Date = Today,
                    MaxParticipants = 10,
                },
                new Competition
                {
                    Id = 4,
                    Name = "Через 10 днів",
                    Date = Today.AddDays(10),
                    MaxParticipants = 10,
                },
                new Competition
                {
                    Id = 5,
                    Name = "Через 20 днів",
                    Date = Today.AddDays(20),
                    MaxParticipants = 10,
                },
            ]);
        _registrationRepositoryMock.Setup(r => r.CountByCompetition()).Returns([]);

        // Act
        var upcoming = _service.GetUpcoming(3);

        // Assert
        Assert.Equal(
            ["Сьогодні", "Через 10 днів", "Через 20 днів"],
            upcoming.Select(i => i.Competition.Name)
        );
        Assert.DoesNotContain(upcoming, i => i.Competition.Name == "Минуле");
    }

    /// <summary>
    /// Для кожного змагання у списку рахуються учасники, вільні місця та статус реєстрації.
    /// </summary>
    [Fact]
    public void GetListItems_CalculatesParticipantsFreePlacesAndStatus()
    {
        // Arrange
        _competitionRepositoryMock
            .Setup(c => c.GetAll())
            .Returns([
                new Competition
                {
                    Id = 1,
                    Name = "Kyiv Open",
                    Location = "Київ",
                    Date = Today.AddDays(30),
                    MaxParticipants = 2,
                },
                new Competition
                {
                    Id = 2,
                    Name = "Кубок Лева",
                    Location = "Львів",
                    Date = Today.AddDays(30),
                    MaxParticipants = 10,
                },
            ]);
        _registrationRepositoryMock
            .Setup(r => r.CountByCompetition())
            .Returns(new Dictionary<int, int> { [1] = 2 });

        // Act
        var items = _service.GetListItems(null);

        // Assert
        var full = items.Single(i => i.Competition.Id == 1);
        var open = items.Single(i => i.Competition.Id == 2);
        Assert.Equal(RegistrationStatus.Full, full.Status);
        Assert.Equal(0, full.FreePlaces);
        Assert.Equal(RegistrationStatus.Open, open.Status);
        Assert.Equal(0, open.RegisteredCount);
        Assert.Equal(10, open.FreePlaces);
    }

    /// <summary>
    /// Пошук змагань працює за містом без урахування регістру.
    /// </summary>
    [Fact]
    public void Search_ByCityIgnoringCase_ReturnsMatchingCompetitions()
    {
        // Arrange
        _competitionRepositoryMock
            .Setup(c => c.GetAll())
            .Returns([
                new Competition
                {
                    Id = 1,
                    Name = "Kyiv Open",
                    Location = "Київ",
                    Date = Today.AddDays(30),
                    MaxParticipants = 10,
                },
                new Competition
                {
                    Id = 2,
                    Name = "Кубок Лева",
                    Location = "Львів",
                    Date = Today.AddDays(40),
                    MaxParticipants = 10,
                },
            ]);

        // Act
        var found = _service.Search("ЛЬВІВ");

        // Assert
        var competition = Assert.Single(found);
        Assert.Equal("Кубок Лева", competition.Name);
        Assert.NotEqual("Kyiv Open", competition.Name);
    }
}
