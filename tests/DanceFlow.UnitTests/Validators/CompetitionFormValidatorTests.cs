using DanceFlow.Web.Validators;
using DanceFlow.Web.ViewModels;

namespace DanceFlow.UnitTests.Validators;

/// <summary>
/// Модульні тести валідатора форми змагання: обов'язкові поля, коректність дати, межі ліміту учасників.
/// </summary>
public class CompetitionFormValidatorTests
{
    private readonly CompetitionFormValidator _validator = new();

    private static CompetitionFormModel ValidForm() =>
        new()
        {
            Name = "Kyiv Open",
            Date = new DateTime(2027, 3, 15),
            Location = "Київ",
            MaxParticipants = 20,
        };

    /// <summary>
    /// Коректно заповнена форма змагання проходить перевірку без помилок.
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
    }

    /// <summary>
    /// Форма без назви, дати та місця повертає окрему помилку для кожного з цих полів.
    /// </summary>
    [Fact]
    public void Validate_EmptyRequiredFields_ReturnsErrorForEachField()
    {
        // Arrange
        var form = new CompetitionFormModel
        {
            Name = " ",
            Date = null,
            Location = "",
            MaxParticipants = 20,
        };

        // Act
        var result = _validator.Validate(form);

        // Assert
        var fields = result.Errors.Select(e => e.PropertyName).ToList();
        Assert.Equal(3, fields.Count);
        Assert.Contains(nameof(CompetitionFormModel.Name), fields);
        Assert.Contains(nameof(CompetitionFormModel.Date), fields);
        Assert.Contains(nameof(CompetitionFormModel.Location), fields);
    }

    /// <summary>
    /// Дата за замовчуванням (01.01.0001) вважається некоректною.
    /// </summary>
    [Fact]
    public void Validate_DefaultDate_ReturnsDateError()
    {
        // Arrange
        var form = ValidForm();
        form.Date = default(DateTime);

        // Act
        var result = _validator.Validate(form);

        // Assert
        Assert.Equal(
            "Вкажіть коректну дату проведення змагання.",
            Assert.Single(result.Errors).ErrorMessage
        );
    }

    /// <summary>
    /// Ліміт учасників на межах і всередині діапазону 1–500 приймається.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    [InlineData(500)]
    public void Validate_MaxParticipantsWithinRange_IsValid(int maxParticipants)
    {
        // Arrange
        var form = ValidForm();
        form.MaxParticipants = maxParticipants;

        // Act
        var result = _validator.Validate(form);

        // Assert
        Assert.True(result.IsValid);
    }

    /// <summary>
    /// Ліміт учасників поза діапазоном 1–500 або незаповнений ліміт відхиляються.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(501)]
    [InlineData(null)]
    public void Validate_MaxParticipantsInvalid_ReturnsError(int? maxParticipants)
    {
        // Arrange
        var form = ValidForm();
        form.MaxParticipants = maxParticipants;

        // Act
        var result = _validator.Validate(form);

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal(
            nameof(CompetitionFormModel.MaxParticipants),
            Assert.Single(result.Errors).PropertyName
        );
    }

    /// <summary>
    /// Місце проведення довжиною 101 символ відхиляється.
    /// </summary>
    [Fact]
    public void Validate_LocationOf101Characters_ReturnsLengthError()
    {
        // Arrange
        var form = ValidForm();
        form.Location = new string('к', 101);

        // Act
        var result = _validator.Validate(form);

        // Assert
        Assert.Equal(
            "Місце проведення має містити не більше 100 символів.",
            Assert.Single(result.Errors).ErrorMessage
        );
    }

    /// <summary>
    /// Пробіли на початку й у кінці не враховуються в довжині назви змагання.
    /// </summary>
    [Fact]
    public void Validate_NameOf100CharactersWithSurroundingSpaces_IsValid()
    {
        // Arrange
        var form = ValidForm();
        form.Name = " " + new string('н', 100) + " ";

        // Act
        var result = _validator.Validate(form);

        // Assert
        Assert.True(result.IsValid);
    }
}
