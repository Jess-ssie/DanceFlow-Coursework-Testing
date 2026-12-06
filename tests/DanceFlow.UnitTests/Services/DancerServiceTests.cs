using DanceFlow.Web.Data.Repositories;
using DanceFlow.Web.Models;
using DanceFlow.Web.Services;
using DanceFlow.Web.Validators;
using DanceFlow.Web.ViewModels;
using Moq;

namespace DanceFlow.UnitTests.Services;

/// <summary>
/// Модульні тести сервісу танцюристів: створення, редагування, видалення та пошук (репозиторії замінено мок-об'єктами Moq).
/// </summary>
public class DancerServiceTests
{
    private readonly Mock<IDancerRepository> _dancerRepositoryMock = new();
    private readonly Mock<IClubRepository> _clubRepositoryMock = new();
    private readonly DancerService _service;

    public DancerServiceTests()
    {
        _clubRepositoryMock
            .Setup(c => c.GetById(1))
            .Returns(
                new Club
                {
                    Id = 1,
                    Name = "Грація",
                    City = "Київ",
                }
            );
        _service = new DancerService(
            _dancerRepositoryMock.Object,
            _clubRepositoryMock.Object,
            new DancerFormValidator()
        );
    }

    private static DancerFormModel Form(
        string name = "Олена Коваль",
        int? age = 19,
        int? clubId = 1
    ) =>
        new()
        {
            Name = name,
            Age = age,
            ClubId = clubId,
        };

    private void SetupDancerList()
    {
        var gracia = new Club
        {
            Id = 1,
            Name = "Грація",
            City = "Київ",
        };
        var vals = new Club
        {
            Id = 2,
            Name = "Вальс",
            City = "Львів",
        };
        _dancerRepositoryMock
            .Setup(d => d.GetAll())
            .Returns([
                new Dancer
                {
                    Id = 1,
                    Name = "Ігор Петренко",
                    Age = 22,
                    ClubId = 2,
                    Club = vals,
                },
                new Dancer
                {
                    Id = 2,
                    Name = "Марія Бондар",
                    Age = 17,
                    ClubId = 1,
                    Club = gracia,
                },
                new Dancer
                {
                    Id = 3,
                    Name = "Олена Коваль",
                    Age = 19,
                    ClubId = 1,
                    Club = gracia,
                },
            ]);
    }

    /// <summary>
    /// Коректний танцюрист зберігається один раз, а пробіли навколо імені прибираються.
    /// </summary>
    [Fact]
    public void Create_ValidForm_AddsTrimmedDancer()
    {
        // Arrange
        var form = Form(name: "  Олена Коваль  ");

        // Act
        var result = _service.Create(form);

        // Assert
        Assert.True(result.Succeeded);
        _dancerRepositoryMock.Verify(
            d =>
                d.Add(It.Is<Dancer>(x => x.Name == "Олена Коваль" && x.Age == 19 && x.ClubId == 1)),
            Times.Once
        );
    }

    /// <summary>
    /// Некоректна форма не зберігається, а існування клубу навіть не перевіряється.
    /// </summary>
    [Fact]
    public void Create_InvalidForm_DoesNotAddDancer()
    {
        // Arrange
        var form = Form(age: 2);

        // Act
        var result = _service.Create(form);

        // Assert
        Assert.False(result.Succeeded);
        Assert.NotEmpty(result.Errors);
        _dancerRepositoryMock.Verify(d => d.Add(It.IsAny<Dancer>()), Times.Never);
        _clubRepositoryMock.Verify(c => c.GetById(It.IsAny<int>()), Times.Never);
    }

    /// <summary>
    /// Танцюриста не можна додати до клубу, якого не існує.
    /// </summary>
    [Fact]
    public void Create_ClubDoesNotExist_ReturnsClubError()
    {
        // Arrange
        var form = Form(clubId: 99);

        // Act
        var result = _service.Create(form);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(nameof(DancerFormModel.ClubId), error.Field);
        Assert.Equal("Обраний клуб не існує.", error.Message);
        _dancerRepositoryMock.Verify(d => d.Add(It.IsAny<Dancer>()), Times.Never);
    }

    /// <summary>
    /// Передавання порожньої форми замість даних є помилкою програміста і спричиняє виняток.
    /// </summary>
    [Fact]
    public void Create_NullForm_ThrowsArgumentNullException()
    {
        // Arrange
        DancerFormModel form = null!;

        // Act
        var action = () => _service.Create(form);

        // Assert
        Assert.Throws<ArgumentNullException>(action);
    }

    /// <summary>
    /// Редагування наявного танцюриста зберігає нові дані з тим самим ідентифікатором.
    /// </summary>
    [Fact]
    public void Update_ExistingDancer_SavesChangesWithSameId()
    {
        // Arrange
        _dancerRepositoryMock.Setup(d => d.Update(It.IsAny<Dancer>())).Returns(true);

        // Act
        var result = _service.Update(5, Form(name: "Олена Шевчук", age: 20));

        // Assert
        Assert.True(result.Succeeded);
        _dancerRepositoryMock.Verify(
            d => d.Update(It.Is<Dancer>(x => x.Id == 5 && x.Name == "Олена Шевчук" && x.Age == 20)),
            Times.Once
        );
    }

    /// <summary>
    /// Редагування неіснуючого танцюриста повертає «не знайдено».
    /// </summary>
    [Fact]
    public void Update_MissingDancer_ReturnsNotFound()
    {
        // Arrange
        _dancerRepositoryMock.Setup(d => d.Update(It.IsAny<Dancer>())).Returns(false);

        // Act
        var result = _service.Update(99, Form());

        // Assert
        Assert.True(result.IsNotFound);
    }

    /// <summary>
    /// Видалення неіснуючого танцюриста повертає false.
    /// </summary>
    [Fact]
    public void Delete_MissingDancer_ReturnsFalse()
    {
        // Arrange
        _dancerRepositoryMock.Setup(d => d.Delete(99)).Returns(false);

        // Act
        var deleted = _service.Delete(99);

        // Assert
        Assert.False(deleted);
    }

    /// <summary>
    /// Порожній пошуковий запит повертає всіх танцюристів.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Search_EmptyQuery_ReturnsAllDancers(string? query)
    {
        // Arrange
        SetupDancerList();

        // Act
        var found = _service.Search(query);

        // Assert
        Assert.Equal(3, found.Count);
    }

    /// <summary>
    /// Пошук за ім'ям не залежить від регістру літер.
    /// </summary>
    [Fact]
    public void Search_NameInUpperCase_FindsDancer()
    {
        // Arrange
        SetupDancerList();

        // Act
        var found = _service.Search("ОЛЕНА");

        // Assert
        Assert.Equal("Олена Коваль", Assert.Single(found).Name);
    }

    /// <summary>
    /// Пошук за частиною назви клубу повертає всіх членів цього клубу.
    /// </summary>
    [Fact]
    public void Search_PartOfClubName_ReturnsClubMembers()
    {
        // Arrange
        SetupDancerList();

        // Act
        var found = _service.Search(" грац ");

        // Assert
        Assert.Equal(2, found.Count);
        Assert.All(found, d => Assert.Equal("Грація", d.Club!.Name));
        Assert.DoesNotContain(found, d => d.Name == "Ігор Петренко");
    }

    /// <summary>
    /// Пошук без збігів повертає порожній список, а дані читаються з репозиторію лише один раз.
    /// </summary>
    [Fact]
    public void Search_NoMatches_ReturnsEmptyList()
    {
        // Arrange
        SetupDancerList();

        // Act
        var found = _service.Search("xyz");

        // Assert
        Assert.Empty(found);
        _dancerRepositoryMock.Verify(d => d.GetAll(), Times.Once);
    }
}
