using NUnit.Framework;
using OpenQA.Selenium;

namespace DanceFlow.UiTests.Tests;

/// <summary>
/// UI-тести розділу «Клуби»: створення, заборона дубліката в місті, заборона видалення клубу з танцюристами.
/// </summary>
public class ClubsTests : UiTestBase
{
    [Test]
    public void Clubs_CreateValidClub_ClubAppearsInList()
    {
        var name = Unique("Грація");

        CreateClub(name, "Київ");

        Assert.That(SuccessMessage(), Is.EqualTo("Клуб додано."));
        Assert.That(RowWith("clubs-table", name).Text, Does.Contain("Київ"));
    }

    [Test]
    public void Clubs_CreateDuplicateInSameCity_ShowsErrorAndKeepsOneClub()
    {
        var name = Unique("Вальс");
        CreateClub(name, "Львів");

        Open("/Clubs/Create");
        Type("Name", "  " + name.ToUpper() + " ");
        Type("City", "львів");
        ClickById("save-button");

        Assert.That(FieldError("Name"), Is.EqualTo("Клуб з такою назвою в цьому місті вже існує."));
        Open("/Clubs");
        var rows = Driver.FindElements(
            By.XPath($"//table[@id='clubs-table']//td[normalize-space()='{name}']")
        );
        Assert.That(rows, Has.Count.EqualTo(1));
    }

    [Test]
    public void Clubs_DeleteClubWithDancer_ShowsErrorAndClubRemains()
    {
        var club = Unique("Ритм");
        var dancer = Unique("Олена Коваль");
        CreateClub(club, "Одеса");
        CreateDancer(dancer, 19, club, "Одеса");

        Open("/Clubs");
        ClickAndWaitForNewPage(RowWith("clubs-table", club).FindElement(By.LinkText("Видалити")));
        ClickById("confirm-delete");

        Assert.That(
            ErrorMessage(),
            Is.EqualTo("Не можна видалити клуб, у якому є танцюристи (1).")
        );
        Assert.That(Driver.FindElement(By.Id("club-name")).Text, Is.EqualTo(club));
        Assert.That(RowExists("club-dancers", dancer), Is.True);
    }
}
