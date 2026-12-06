using NUnit.Framework;
using OpenQA.Selenium;

namespace DanceFlow.UiTests.Tests;

/// <summary>
/// UI-тести розділу «Змагання»: створення, межа дати в 7 днів, редагування, заборона однакових змагань, каскадне видалення реєстрацій.
/// </summary>
public class CompetitionsTests : UiTestBase
{
    [Test]
    public void Competitions_CreateWithDateInSevenDays_AppearsWithOpenRegistration()
    {
        var name = Unique("Kyiv Open");
        var date = Today.AddDays(7);

        CreateCompetition(name, date, "Київ", 20);

        Assert.That(SuccessMessage(), Is.EqualTo("Змагання створено."));
        var row = RowWith("competitions-table", name);
        Assert.That(row.Text, Does.Contain(date.ToString("dd.MM.yyyy")));
        Assert.That(row.FindElement(By.CssSelector(".participants")).Text, Is.EqualTo("0 з 20"));
        Assert.That(
            row.FindElement(By.CssSelector(".status-badge")).Text,
            Is.EqualTo("Реєстрація відкрита")
        );
    }

    [Test]
    public void Competitions_CreateWithDateInSixDays_ShowsDateErrorAndIsNotSaved()
    {
        var name = Unique("Кубок Лева");

        Open("/Competitions/Create");
        FillCompetitionForm(name, Today.AddDays(6), "Львів", 20);
        ClickById("save-button");

        Assert.That(
            FieldError("Date"),
            Is.EqualTo("Змагання потрібно планувати щонайменше за 7 дн. до проведення.")
        );
        Open("/Competitions?search=" + Uri.EscapeDataString(name));
        Assert.That(NoResultsMessage(), Does.Contain(name));
    }

    [Test]
    public void Competitions_CreateSameNameAndDate_ShowsDuplicateErrorButOtherDateIsAllowed()
    {
        var name = Unique("Зимовий вальс");
        var date = Today.AddDays(30);
        CreateCompetition(name, date, "Одеса", 16);

        Open("/Competitions/Create");
        FillCompetitionForm(name.ToUpper(), date, "Київ", 16);
        ClickById("save-button");
        Assert.That(
            FieldError("Name"),
            Is.EqualTo("Змагання з такою назвою на цю дату вже існує.")
        );

        Type("Name", name);
        TypeDate("Date", date.AddDays(1));
        ClickById("save-button");
        Assert.That(SuccessMessage(), Is.EqualTo("Змагання створено."));
        Assert.That(
            Driver.FindElements(
                By.XPath($"//table[@id='competitions-table']//td[normalize-space()='{name}']")
            ),
            Has.Count.EqualTo(2)
        );
    }

    [Test]
    public void Competitions_DeleteWithParticipant_RemovesRegistrationButKeepsDancer()
    {
        var club = Unique("Грація");
        var dancer = Unique("Олена Коваль");
        var competition = Unique("Осінній кубок");
        CreateClub(club, "Київ");
        CreateDancer(dancer, 19, club, "Київ");
        CreateCompetition(competition, Today.AddDays(20), "Київ", 10);
        OpenCompetition(competition);
        RegisterOnOpenedCompetition(dancer, club);
        SuccessMessage();

        Open("/Competitions?search=" + Uri.EscapeDataString(competition));
        ClickAndWaitForNewPage(
            RowWith("competitions-table", competition).FindElement(By.LinkText("Видалити"))
        );
        ClickById("confirm-delete");

        Assert.That(SuccessMessage(), Is.EqualTo("Змагання видалено."));
        Open("/Competitions?search=" + Uri.EscapeDataString(competition));
        Assert.That(NoResultsMessage(), Does.Contain(competition));
        OpenDancer(dancer);
        Assert.That(
            Driver.FindElement(By.Id("no-competitions")).Text,
            Is.EqualTo("Танцюрист ще не зареєстрований на жодне змагання.")
        );
    }

    [Test]
    public void Competitions_EditLocationAndLimit_DetailsShowNewData()
    {
        var name = Unique("Літній кубок");
        var date = Today.AddDays(40);
        CreateCompetition(name, date, "Київ", 10);

        OpenCompetition(name);
        ClickAndWaitForNewPage(Driver.FindElement(By.LinkText("Редагувати")));
        Type("Location", "Харків");
        Type("MaxParticipants", "24");
        ClickById("save-button");

        Assert.That(SuccessMessage(), Is.EqualTo("Зміни збережено."));
        Assert.That(Driver.FindElement(By.Id("competition-location")).Text, Is.EqualTo("Харків"));
        Assert.That(Driver.FindElement(By.Id("participants-count")).Text, Is.EqualTo("0 з 24"));
        Assert.That(Driver.FindElement(By.Id("competition-date")).Text, Is.EqualTo(date.ToString("dd.MM.yyyy")));
    }
}
