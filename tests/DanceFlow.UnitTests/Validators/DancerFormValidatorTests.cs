using DanceFlow.Web.Validators;
using DanceFlow.Web.ViewModels;

namespace DanceFlow.UnitTests.Validators;

/// <summary>
/// Модульні тести валідатора форми танцюриста: обов'язкові поля, межі віку та довжини імені.
/// </summary>
public class DancerFormValidatorTests
{
    private readonly DancerFormValidator _validator = new();

    private static DancerFormModel ValidForm() =>
        new()
        {
            Name = "Олена Коваль",
            Age = 19,
            ClubId = 1,
        };

    /// <summary>
    /// Коректно заповнена форма танцюриста проходить перевірку без помилок.
    /// </summary>
    [Fact]
    public void Validate_ValidForm_HasNoErrors()
    {
        // Arrange
        var form = ValidForm();

        // Act
        var result = _validator.Validate(form);

        // Assert
        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    /// <summary>
    /// Вік на межах і всередині діапазону 3–110 років приймається.
    /// </summary>
    [Theory]
    [InlineData(3)]
    [InlineData(18)]
    [InlineData(110)]
    public void Validate_AgeWithinRange_IsValid(int age)
    {
        // Arrange
        var form = ValidForm();
        form.Age = age;

        // Act
        var result = _validator.Validate(form);

        // Assert
        Assert.True(result.IsValid);
    }

    /// <summary>
    /// Вік поза діапазоном 3–110 років відхиляється з відповідним повідомленням.
    /// </summary>
    [Theory]
    [InlineData(2)]
    [InlineData(111)]
    [InlineData(-1)]
    public void Validate_AgeOutOfRange_ReturnsAgeError(int age)
    {
        // Arrange
        var form = ValidForm();
        form.Age = age;

        // Act
        var result = _validator.Validate(form);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            e =>
                e.PropertyName == nameof(DancerFormModel.Age)
                && e.ErrorMessage == "Вік має бути від 3 до 110 років."
        );
    }

    /// <summary>
    /// Незаповнений вік відхиляється з повідомленням про обов'язкове поле.
    /// </summary>
    [Fact]
    public void Validate_MissingAge_ReturnsRequiredError()
    {
        // Arrange
        var form = ValidForm();
        form.Age = null;

        // Act
        var result = _validator.Validate(form);

        // Assert
        Assert.Equal("Вкажіть вік танцюриста.", Assert.Single(result.Errors).ErrorMessage);
    }

    /// <summary>
    /// Порожнє ім'я або ім'я лише з пробілів відхиляється.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_EmptyName_ReturnsNameError(string? name)
    {
        // Arrange
        var form = ValidForm();
        form.Name = name;

        // Act
        var result = _validator.Validate(form);

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal(nameof(DancerFormModel.Name), Assert.Single(result.Errors).PropertyName);
    }

    /// <summary>
    /// Ім'я довжиною рівно 100 символів допустиме (верхня межа).
    /// </summary>
    [Fact]
    public void Validate_NameOf100Characters_IsValid()
    {
        // Arrange
        var form = ValidForm();
        form.Name = new string('а', 100);

        // Act
        var result = _validator.Validate(form);

        // Assert
        Assert.True(result.IsValid);
    }

    /// <summary>
    /// Ім'я довжиною 101 символ відхиляється (перша недопустима довжина).
    /// </summary>
    [Fact]
    public void Validate_NameOf101Characters_ReturnsLengthError()
    {
        // Arrange
        var form = ValidForm();
        form.Name = new string('а', 101);

        // Act
        var result = _validator.Validate(form);

        // Assert
        Assert.Equal(
            "Ім'я має містити не більше 100 символів.",
            Assert.Single(result.Errors).ErrorMessage
        );
    }

    /// <summary>
    /// Пробіли на початку й у кінці не враховуються в довжині імені, бо під час збереження вони обрізаються.
    /// </summary>
    [Fact]
    public void Validate_NameOf100CharactersWithSurroundingSpaces_IsValid()
    {
        // Arrange
        var form = ValidForm();
        form.Name = "  " + new string('а', 100) + "  ";

        // Act
        var result = _validator.Validate(form);

        // Assert
        Assert.True(result.IsValid);
    }

    /// <summary>
    /// Форма без обраного клубу відхиляється.
    /// </summary>
    [Fact]
    public void Validate_MissingClub_ReturnsClubError()
    {
        // Arrange
        var form = ValidForm();
        form.ClubId = null;

        // Act
        var result = _validator.Validate(form);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(nameof(DancerFormModel.ClubId), error.PropertyName);
        Assert.Equal("Оберіть клуб.", error.ErrorMessage);
    }
}
