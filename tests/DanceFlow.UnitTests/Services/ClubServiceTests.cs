using DanceFlow.Web.Data.Repositories;
using DanceFlow.Web.Models;
using DanceFlow.Web.Services;
using DanceFlow.Web.Validators;
using DanceFlow.Web.ViewModels;
using Moq;

namespace DanceFlow.UnitTests.Services;

public class ClubServiceTests
{
    private readonly Mock<IClubRepository> clubs = new();
    private readonly Mock<IDancerRepository> dancers = new();
    private readonly ClubService service;

    public ClubServiceTests()
    {
        clubs.Setup(c => c.GetAll()).Returns([new Club { Id = 1, Name = "Грація", City = "Київ" }]);
        clubs.Setup(c => c.GetById(1)).Returns(new Club { Id = 1, Name = "Грація", City = "Київ" });
        service = new ClubService(clubs.Object, dancers.Object, new ClubFormValidator());
    }

    /// <summary>
    /// Новий клуб зберігається з обрізаними пробілами в назві та місті.
    /// </summary>
    [Fact]
    public void Create_NewClub_AddsTrimmedClub()
    {
        // Arrange
        var form = new ClubFormModel { Name = " Вальс ", City = " Львів " };

        // Act
        var result = service.Create(form);

        // Assert
        Assert.True(result.Succeeded);
        clubs.Verify(c => c.Add(It.Is<Club>(x => x.Name == "Вальс" && x.City == "Львів")), Times.Once);
    }

    /// <summary>
    /// Клуб з такою самою назвою в тому самому місті не створюється, навіть якщо відрізняється регістр.
    /// </summary>
    [Theory]
    [InlineData("Грація", "Київ")]
    [InlineData("грація", "КИЇВ")]
    [InlineData("  ГРАЦІЯ ", " київ")]
    public void Create_DuplicateNameAndCity_ReturnsError(string name, string city)
    {
        // Arrange
        var form = new ClubFormModel { Name = name, City = city };

        // Act
        var result = service.Create(form);

        // Assert
        Assert.Equal("Клуб з такою назвою в цьому місті вже існує.", Assert.Single(result.Errors).Message);
        clubs.Verify(c => c.Add(It.IsAny<Club>()), Times.Never);
    }

    /// <summary>
    /// Однакова назва клубу дозволена, якщо клуб в іншому місті.
    /// </summary>
    [Fact]
    public void Create_SameNameInOtherCity_AddsClub()
    {
        // Arrange
        var form = new ClubFormModel { Name = "Грація", City = "Львів" };

        // Act
        var result = service.Create(form);

        // Assert
        Assert.True(result.Succeeded);
        clubs.Verify(c => c.Add(It.IsAny<Club>()), Times.Once);
    }

    /// <summary>
    /// Збереження клубу без змін назви не вважається дублікатом самого себе.
    /// </summary>
    [Fact]
    public void Update_KeepSameName_SavesChanges()
    {
        // Arrange
        clubs.Setup(c => c.Update(It.IsAny<Club>())).Returns(true);
        var form = new ClubFormModel { Name = "Грація", City = "Київ" };

        // Act
        var result = service.Update(1, form);

        // Assert
        Assert.True(result.Succeeded);
        clubs.Verify(c => c.Update(It.Is<Club>(x => x.Id == 1)), Times.Once);
    }

    /// <summary>
    /// Перейменування клубу на назву іншого клубу з того самого міста відхиляється.
    /// </summary>
    [Fact]
    public void Update_RenameToExistingClub_ReturnsError()
    {
        // Arrange
        var form = new ClubFormModel { Name = "Грація", City = "Київ" };

        // Act
        var result = service.Update(2, form);

        // Assert
        Assert.False(result.Succeeded);
        clubs.Verify(c => c.Update(It.IsAny<Club>()), Times.Never);
    }

    /// <summary>
    /// Клуб, у якому є танцюристи, не видаляється; повідомлення містить їхню кількість.
    /// </summary>
    [Fact]
    public void Delete_ClubWithDancers_ReturnsErrorAndDoesNotDelete()
    {
        // Arrange
        dancers.Setup(d => d.CountByClubId(1)).Returns(3);

        // Act
        var result = service.Delete(1);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Contains("(3)", result.Errors.Single().Message);
        clubs.Verify(c => c.Delete(It.IsAny<int>()), Times.Never);
    }

    /// <summary>
    /// Клуб без танцюристів видаляється після перевірки кількості його учасників.
    /// </summary>
    [Fact]
    public void Delete_EmptyClub_DeletesClub()
    {
        // Arrange
        dancers.Setup(d => d.CountByClubId(1)).Returns(0);

        // Act
        var result = service.Delete(1);

        // Assert
        Assert.True(result.Succeeded);
        dancers.Verify(d => d.CountByClubId(1), Times.AtLeastOnce);
        clubs.Verify(c => c.Delete(1), Times.Once);
    }

    /// <summary>
    /// Видалення неіснуючого клубу повертає «не знайдено» без зайвих звернень до даних танцюристів.
    /// </summary>
    [Fact]
    public void Delete_MissingClub_ReturnsNotFound()
    {
        // Arrange
        clubs.Setup(c => c.GetById(99)).Returns((Club?)null);

        // Act
        var result = service.Delete(99);

        // Assert
        Assert.True(result.IsNotFound);
        dancers.Verify(d => d.CountByClubId(It.IsAny<int>()), Times.Never);
    }

    /// <summary>
    /// Пошук клубу за ідентифікатором повертає null для неіснуючого запису і об'єкт для наявного.
    /// </summary>
    [Fact]
    public void GetById_ReturnsClubOrNull()
    {
        // Arrange
        clubs.Setup(c => c.GetById(99)).Returns((Club?)null);

        // Act
        var existing = service.GetById(1);
        var missing = service.GetById(99);

        // Assert
        Assert.NotNull(existing);
        Assert.Null(missing);
    }
}
