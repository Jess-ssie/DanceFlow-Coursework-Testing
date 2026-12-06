using DanceFlow.Web.Models;
using DanceFlow.Web.Services;

namespace DanceFlow.UnitTests.Services;

/// <summary>
/// Модульні тести правил визначення статусу реєстрації на змагання.
/// </summary>
public class RegistrationRulesTests
{
    private static readonly DateTime Today = new(2026, 12, 1);

    /// <summary>
    /// Статус реєстрації визначається датою змагання, порогом закриття (3 дні) і кількістю зареєстрованих учасників.
    /// </summary>
    [Theory]
    [InlineData(-1, 0, 10, RegistrationStatus.Finished)]
    [InlineData(0, 0, 10, RegistrationStatus.Closed)]
    [InlineData(3, 0, 10, RegistrationStatus.Closed)]
    [InlineData(4, 0, 10, RegistrationStatus.Open)]
    [InlineData(4, 9, 10, RegistrationStatus.Open)]
    [InlineData(4, 10, 10, RegistrationStatus.Full)]
    [InlineData(30, 12, 10, RegistrationStatus.Full)]
    public void GetStatus_ReturnsExpectedStatus(
        int daysFromToday,
        int registered,
        int max,
        RegistrationStatus expected
    )
    {
        // Arrange
        var competition = new Competition
        {
            Date = Today.AddDays(daysFromToday),
            MaxParticipants = max,
        };

        // Act
        var status = RegistrationRules.GetStatus(competition, registered, Today, closingDays: 3);

        // Assert
        Assert.Equal(expected, status);
    }

    /// <summary>
    /// Для заповненого змагання, до якого вже менше 3 днів, пріоритет має статус «Реєстрацію закрито».
    /// </summary>
    [Fact]
    public void GetStatus_FullAndClosed_ReturnsClosed()
    {
        // Arrange
        var competition = new Competition { Date = Today.AddDays(2), MaxParticipants = 5 };

        // Act
        var status = RegistrationRules.GetStatus(competition, 5, Today, closingDays: 3);

        // Assert
        Assert.Equal(RegistrationStatus.Closed, status);
        Assert.NotEqual(RegistrationStatus.Full, status);
    }
}
