using NUnit.Framework;
using OpenQA.Selenium;

namespace DanceFlow.UiTests.Tests;

/// <summary>
/// UI-тести розділу «Танцюристи»: створення, перевірка віку, редагування, видалення з реєстраціями, пошук за клубом.
/// </summary>
public class DancersTests : UiTestBase
{
    [Test]
    public void Dancers_CreateValidDancer_ShownInListWithClub()
    {
        var club = Unique("Грація");
        var dancer = Unique("Марія Бондар");
        CreateClub(club, "Київ");

        CreateDancer(dancer, 17, club, "Київ");

        Assert.That(SuccessMessage(), Is.EqualTo("Танцюриста додано."));
        var cells = RowWith("dancers-table", dancer).FindElements(By.TagName("td"));
        Assert.That(cells[1].Text, Is.EqualTo("17"));
        Assert.That(cells[2].Text, Is.EqualTo(club));
    }

    [Test]
    public void Dancers_CreateWithAgeTwo_ShowsAgeErrorAndDancerIsNotSaved()
    {
        var club = Unique("Грація");
        var dancer = Unique("Іван Мельник");
        CreateClub(club, "Київ");

        Open("/Dancers/Create");
        Type("Name", dancer);
        Type("Age", "2");
        Choose("ClubId", $"{club} (Київ)");
        ClickById("save-button");

        Assert.That(FieldError("Age"), Is.EqualTo("Вік має бути від 3 до 110 років."));
        Assert.That(Driver.FindElement(By.Id("Name")).GetAttribute("value"), Is.EqualTo(dancer));
        Open("/Dancers?search=" + Uri.EscapeDataString(dancer));
        Assert.That(NoResultsMessage(), Does.Contain(dancer));
    }

    [Test]
    public void Dancers_EditAgeAndClub_DetailsShowNewData()
    {
        var firstClub = Unique("Грація");
        var secondClub = Unique("Вальс");
        var dancer = Unique("Ігор Петренко");
        CreateClub(firstClub, "Київ");
        CreateClub(secondClub, "Львів");
        CreateDancer(dancer, 22, firstClub, "Київ");

        OpenDancer(dancer);
        ClickAndWaitForNewPage(Driver.FindElement(By.LinkText("Редагувати")));
        Type("Age", "23");
        Choose("ClubId", $"{secondClub} (Львів)");
        ClickById("save-button");

        Assert.That(SuccessMessage(), Is.EqualTo("Зміни збережено."));
        Assert.That(Driver.FindElement(By.Id("dancer-age")).Text, Is.EqualTo("23"));
        Assert.That(Driver.FindElement(By.Id("dancer-club")).Text, Is.EqualTo(secondClub));
    }

    [Test]
    public void Dancers_SearchByClubInUpperCase_ShowsOnlyClubMembers()
    {
        var club = Unique("Фокстрот");
        var otherClub = Unique("Танго");
        var first = Unique("Анна Ткач");
        var second = Unique("Денис Ковальчук");
        var other = Unique("Софія Лисенко");
        CreateClub(club, "Дніпро");
        CreateClub(otherClub, "Дніпро");
        CreateDancer(first, 15, club, "Дніпро");
        CreateDancer(second, 16, club, "Дніпро");
        CreateDancer(other, 15, otherClub, "Дніпро");

        Open("/Dancers");
        Search(club.ToUpper());

        var rows = Driver.FindElements(By.CssSelector("#dancers-table tbody tr"));
        Assert.That(rows, Has.Count.EqualTo(2));
        Assert.That(
            RowExists("dancers-table", first) && RowExists("dancers-table", second),
            Is.True
        );
        Assert.That(RowExists("dancers-table", other), Is.False);

        Search(Unique("немає такого"));
        Assert.That(NoResultsMessage(), Does.StartWith("Нічого не знайдено за запитом"));
    }

    [Test]
    public void Dancers_DeleteRegisteredDancer_RemovedFromListAndCompetition()
    {
        var club = Unique("Грація");
        var dancer = Unique("Олена Коваль");
        var other = Unique("Ігор Петренко");
        var competition = Unique("Кубок Подолу");
        CreateClub(club, "Київ");
        CreateDancer(dancer, 19, club, "Київ");
        CreateDancer(other, 21, club, "Київ");
        CreateCompetition(competition, Today.AddDays(25), "Київ", 10);
        OpenCompetition(competition);
        RegisterOnOpenedCompetition(dancer, club);
        SuccessMessage();
        RegisterOnOpenedCompetition(other, club);
        SuccessMessage();

        Open("/Dancers?search=" + Uri.EscapeDataString(dancer));
        ClickAndWaitForNewPage(RowWith("dancers-table", dancer).FindElement(By.LinkText("Видалити")));
        ClickById("confirm-delete");

        Assert.That(SuccessMessage(), Is.EqualTo("Танцюриста видалено."));
        Open("/Dancers?search=" + Uri.EscapeDataString(dancer));
        Assert.That(NoResultsMessage(), Does.Contain(dancer));
        OpenCompetition(competition);
        Assert.That(Driver.FindElement(By.Id("participants-count")).Text, Is.EqualTo("1 з 10"));
        Assert.That(RowExists("participants-table", dancer), Is.False);
        Assert.That(RowExists("participants-table", other), Is.True);
    }
}
