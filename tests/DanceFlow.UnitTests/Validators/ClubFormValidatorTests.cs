using DanceFlow.Web.Validators;
using DanceFlow.Web.ViewModels;

namespace DanceFlow.UnitTests.Validators;

public class ClubFormValidatorTests
{
    private readonly ClubFormValidator validator = new();

    /// <summary>
    /// Клуб із назвою та містом проходить перевірку.
    /// </summary>
    [Fact]
    public void Validate_ValidForm_HasNoErrors()
    {
        // Arrange
        var form = new ClubFormModel { Name = "Грація", City = "Київ" };

        // Act
        var result = validator.Validate(form);

        // Assert
        Assert.True(result.IsValid);
    }

    /// <summary>
    /// Клуб без назви й міста повертає дві помилки з відповідними повідомленнями.
    /// </summary>
    [Fact]
    public void Validate_EmptyNameAndCity_ReturnsTwoErrors()
    {
        // Arrange
        var form = new ClubFormModel { Name = "", City = "   " };

        // Act
        var result = validator.Validate(form);

        // Assert
        Assert.Equal(2, result.Errors.Count);
        Assert.Contains(result.Errors, e => e.ErrorMessage == "Вкажіть назву клубу.");
        Assert.Contains(result.Errors, e => e.ErrorMessage == "Вкажіть місто клубу.");
    }

    /// <summary>
    /// Пробіли на початку й у кінці не враховуються в довжині назви клубу.
    /// </summary>
    [Fact]
    public void Validate_NameOf100CharactersWithSurroundingSpaces_IsValid()
    {
        // Arrange
        var form = new ClubFormModel { Name = " " + new string('г', 100) + " ", City = "Київ" };

        // Act
        var result = validator.Validate(form);

        // Assert
        Assert.True(result.IsValid);
    }
}
