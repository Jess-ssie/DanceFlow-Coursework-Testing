using NUnit.Framework;
using OpenQA.Selenium;

namespace DanceFlow.UiTests.Tests;

/// <summary>
/// UI-тести реєстрації учасників: комплексні сценарії з лімітом учасників, скасуванням, одним змаганням на день і закриттям реєстрації.
/// </summary>
public class RegistrationTests : UiTestBase
{
    private string _club = null!;

    [SetUp]
    public void CreateClub()
    {
        _club = Unique("Грація");
        CreateClub(_club, "Київ");
    }

    private string CreateDancer(string name)
    {
        var dancer = Unique(name);
        CreateDancer(dancer, 20, _club, "Київ");
        return dancer;
    }

    private string Status() =>
        Driver.FindElement(By.CssSelector("#competition-status .status-badge")).Text;

    private string ParticipantsCount() => Driver.FindElement(By.Id("participants-count")).Text;

    [Test]
    public void Registration_RegisterDancer_ShownOnCompetitionAndDancerPages()
    {
        var dancer = CreateDancer("Олена Коваль");
        var competition = Unique("Kyiv Open");
        CreateCompetition(competition, Today.AddDays(14), "Київ", 10);

        OpenCompetition(competition);
        RegisterOnOpenedCompetition(dancer, _club);

        Assert.That(SuccessMessage(), Is.EqualTo("Танцюриста зареєстровано."));
        Assert.That(ParticipantsCount(), Is.EqualTo("1 з 10"));
        Assert.That(RowExists("participants-table", dancer), Is.True);
        var options = Driver
            .FindElements(By.CssSelector("#dancer-select option"))
            .Select(o => o.Text);
        Assert.That(options, Does.Not.Contain($"{dancer} ({_club})"));

        OpenDancer(dancer);
        Assert.That(RowExists("dancer-competitions", competition), Is.True);
    }

    [Test]
    public void Registration_LimitReachedThenCancelled_FreesPlaceForAnotherDancer()
    {
        var first = CreateDancer("Ігор Петренко");
        var second = CreateDancer("Марія Бондар");
        var competition = Unique("Кубок столиці");
        CreateCompetition(competition, Today.AddDays(14), "Київ", 1);

        OpenCompetition(competition);
        RegisterOnOpenedCompetition(first, _club);
        Assert.That(SuccessMessage(), Is.EqualTo("Танцюриста зареєстровано."));
        Assert.That(Status(), Is.EqualTo("Місць немає"));

        RegisterOnOpenedCompetition(second, _club);
        Assert.That(ErrorMessage(), Is.EqualTo("Досягнуто ліміту учасників (1)."));
        Assert.That(RowExists("participants-table", second), Is.False);

        ClickAndWaitForNewPage(
            RowWith("participants-table", first).FindElement(By.CssSelector(".cancel-registration"))
        );
        Assert.That(SuccessMessage(), Is.EqualTo("Реєстрацію скасовано."));
        Assert.That(Status(), Is.EqualTo("Реєстрація відкрита"));

        RegisterOnOpenedCompetition(second, _club);
        Assert.That(SuccessMessage(), Is.EqualTo("Танцюриста зареєстровано."));
        Assert.That(RowExists("participants-table", second), Is.True);
        Assert.That(RowExists("participants-table", first), Is.False);
        Assert.That(ParticipantsCount(), Is.EqualTo("1 з 1"));
    }

    [Test]
    public void Registration_ReduceLimitBelowParticipants_ShowsLimitError()
    {
        var first = CreateDancer("Анна Ткач");
        var second = CreateDancer("Денис Ковальчук");
        var competition = Unique("Весняний кубок");
        CreateCompetition(competition, Today.AddDays(21), "Київ", 3);
        OpenCompetition(competition);
        RegisterOnOpenedCompetition(first, _club);
        SuccessMessage();
        RegisterOnOpenedCompetition(second, _club);
        SuccessMessage();

        ClickAndWaitForNewPage(Driver.FindElement(By.LinkText("Редагувати")));
        Type("MaxParticipants", "1");
        ClickById("save-button");

        Assert.That(
            FieldError("MaxParticipants"),
            Is.EqualTo("Ліміт не може бути меншим за кількість уже зареєстрованих учасників (2).")
        );
        OpenCompetition(competition);
        Assert.That(ParticipantsCount(), Is.EqualTo("2 з 3"));
    }

    [Test]
    public void Registration_SecondCompetitionOnSameDay_RejectedUntilFirstIsCancelled()
    {
        var dancer = CreateDancer("Софія Лисенко");
        var morning = Unique("Ранковий турнір");
        var evening = Unique("Вечірній турнір");
        var date = Today.AddDays(15);
        CreateCompetition(morning, date, "Київ", 10);
        CreateCompetition(evening, date, "Київ", 10);
        OpenCompetition(morning);
        RegisterOnOpenedCompetition(dancer, _club);
        SuccessMessage();

        OpenCompetition(evening);
        RegisterOnOpenedCompetition(dancer, _club);
        Assert.That(
            ErrorMessage(),
            Is.EqualTo($"Танцюрист уже зареєстрований на інше змагання цього дня: «{morning}».")
        );

        OpenCompetition(morning);
        ClickAndWaitForNewPage(
            RowWith("participants-table", dancer)
                .FindElement(By.CssSelector(".cancel-registration"))
        );
        SuccessMessage();
        OpenCompetition(evening);
        RegisterOnOpenedCompetition(dancer, _club);

        Assert.That(SuccessMessage(), Is.EqualTo("Танцюриста зареєстровано."));
        OpenDancer(dancer);
        Assert.That(RowExists("dancer-competitions", evening), Is.True);
        Assert.That(RowExists("dancer-competitions", morning), Is.False);
    }

    [Test]
    public void Registration_CompetitionInTwoDays_RegistrationIsClosed()
    {
        var dancer = CreateDancer("Олег Шевчук");
        var competition = Unique("Кубок вихідного дня");
        TestDatabase.AddCompetition(competition, Today.AddDays(2), "Київ", 10);

        OpenCompetition(competition);
        Assert.That(Status(), Is.EqualTo("Реєстрацію закрито"));
        RegisterOnOpenedCompetition(dancer, _club);

        Assert.That(
            ErrorMessage(),
            Is.EqualTo("Реєстрація закривається за 3 дн. до початку змагання.")
        );
        Assert.That(
            Driver.FindElement(By.Id("no-participants")).Text,
            Is.EqualTo("Учасників ще немає.")
        );
    }
}
