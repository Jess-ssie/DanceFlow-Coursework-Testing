using NUnit.Framework;
using OpenQA.Selenium;

namespace DanceFlow.UiTests.Tests;

/// <summary>
/// UI-тести навігації: меню розділів і сторінка «не знайдено».
/// </summary>
public class NavigationTests : UiTestBase
{
    [Test]
    public void Navigation_MenuLinks_OpenAllSections()
    {
        Open("/");

        ClickById("nav-competitions");
        Assert.That(Driver.FindElement(By.TagName("h1")).Text, Is.EqualTo("Змагання"));
        ClickById("nav-dancers");
        Assert.That(Driver.FindElement(By.TagName("h1")).Text, Is.EqualTo("Танцюристи"));
        ClickById("nav-clubs");
        Assert.That(Driver.FindElement(By.TagName("h1")).Text, Is.EqualTo("Клуби"));
        Assert.That(
            Driver.FindElement(By.Id("nav-clubs")).GetAttribute("class"),
            Does.Contain("active")
        );
    }

    [Test]
    public void Navigation_OpenMissingDancer_ShowsNotFoundPageWithHomeLink()
    {
        Open("/Dancers/Details/999999");

        Assert.That(
            Driver.FindElement(By.Id("not-found-title")).Text,
            Is.EqualTo("Сторінку не знайдено")
        );
        Assert.That(Driver.Title, Does.StartWith("Сторінку не знайдено"));

        ClickById("home-link");
        Wait.Until(d => d.Url == HomeUrl + "/");
        Assert.That(Driver.FindElement(By.TagName("h1")).Text, Is.EqualTo("Керування змаганнями"));
    }
}
