using NUnit.Framework;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;

namespace DanceFlow.UiTests;

/// <summary>
/// Базовий клас UI-тестів: запуск і закриття Chrome для кожного тесту та спільні дії зі сторінками застосунку.
/// </summary>
public abstract class UiTestBase
{
    protected const string HomeUrl = TestApplication.HomeUrl;

    protected IWebDriver Driver { get; private set; } = null!;
    protected WebDriverWait Wait { get; private set; } = null!;

    [SetUp]
    public void SetUp()
    {
        var options = new ChromeOptions();
        options.AddArgument("--lang=uk");
        if (Environment.GetEnvironmentVariable("UI_TESTS_HEADLESS") == "1")
        {
            options.AddArgument("--headless=new");
            options.AddArgument("--window-size=1600,1000");
        }

        Driver = new ChromeDriver(options);
        if (Environment.GetEnvironmentVariable("UI_TESTS_HEADLESS") != "1")
        {
            Driver.Manage().Window.Maximize();
        }

        Wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(15));
        Wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
    }

    [TearDown]
    public void TearDown()
    {
        if (Driver is null)
        {
            return;
        }

        var directory = Path.Combine(TestContext.CurrentContext.WorkDirectory, "screenshots");
        Directory.CreateDirectory(directory);
        ((ITakesScreenshot)Driver)
            .GetScreenshot()
            .SaveAsFile(
                Path.Combine(directory, TestContext.CurrentContext.Test.MethodName + ".png")
            );
        Driver.Quit();
    }

    protected static string Unique(string name) => $"{name} {Guid.NewGuid().ToString("N")[..6]}";

    protected void Open(string path) => Driver.Navigate().GoToUrl(HomeUrl + path);

    protected void Type(string fieldId, string text)
    {
        var field = Driver.FindElement(By.Id(fieldId));
        field.Clear();
        field.SendKeys(text);
    }

    protected void TypeDate(string fieldId, DateTime date)
    {
        var field = Driver.FindElement(By.Id(fieldId));
        field.SendKeys(date.ToString("dd.MM.yyyy"));
    }

    protected void Choose(string selectId, string optionText) =>
        new SelectElement(Driver.FindElement(By.Id(selectId))).SelectByText(optionText);

    protected void ClickById(string id) => ClickAndWaitForNewPage(Driver.FindElement(By.Id(id)));

    protected void ClickAndWaitForNewPage(IWebElement element)
    {
        var currentPage = Driver.FindElement(By.TagName("html"));
        element.Click();
        Wait.Until(_ => IsStale(currentPage));
    }

    private static bool IsStale(IWebElement element)
    {
        try
        {
            return !element.Enabled;
        }
        catch (WebDriverException)
        {
            return true;
        }
    }

    protected void Search(string text)
    {
        Type("search-input", text);
        ClickById("search-button");
    }

    protected string SuccessMessage() =>
        Wait.Until(d => d.FindElement(By.Id("success-message"))).Text;

    protected string ErrorMessage() => Wait.Until(d => d.FindElement(By.Id("error-message"))).Text;

    protected string FieldError(string fieldName) =>
        Wait.Until(d =>
        {
            var text = d.FindElement(By.CssSelector($"span[data-valmsg-for='{fieldName}']")).Text;
            return text.Length > 0 ? text : null;
        })!;

    protected string NoResultsMessage() => Wait.Until(d => d.FindElement(By.Id("no-results"))).Text;

    protected IWebElement RowWith(string tableId, string text) =>
        Driver.FindElement(
            By.XPath($"//table[@id='{tableId}']//tr[td[normalize-space()='{text}']]")
        );

    protected bool RowExists(string tableId, string text) =>
        Driver
            .FindElements(By.XPath($"//table[@id='{tableId}']//tr[td[normalize-space()='{text}']]"))
            .Count > 0;

    protected void CreateClub(string name, string city)
    {
        Open("/Clubs/Create");
        Type("Name", name);
        Type("City", city);
        ClickById("save-button");
        SuccessMessage();
    }

    protected void CreateDancer(string name, int age, string clubName, string clubCity)
    {
        Open("/Dancers/Create");
        Type("Name", name);
        Type("Age", age.ToString());
        Choose("ClubId", $"{clubName} ({clubCity})");
        ClickById("save-button");
        SuccessMessage();
    }

    protected void FillCompetitionForm(
        string name,
        DateTime date,
        string location,
        int maxParticipants
    )
    {
        Type("Name", name);
        TypeDate("Date", date);
        Type("Location", location);
        Type("MaxParticipants", maxParticipants.ToString());
    }

    protected void CreateCompetition(
        string name,
        DateTime date,
        string location,
        int maxParticipants
    )
    {
        Open("/Competitions/Create");
        FillCompetitionForm(name, date, location, maxParticipants);
        ClickById("save-button");
        SuccessMessage();
    }

    protected void OpenCompetition(string name)
    {
        Open("/Competitions?search=" + Uri.EscapeDataString(name));
        ClickAndWaitForNewPage(
            RowWith("competitions-table", name).FindElement(By.LinkText("Деталі"))
        );
        Wait.Until(d => d.FindElement(By.Id("competition-name")).Text == name);
    }

    protected void OpenDancer(string name)
    {
        Open("/Dancers?search=" + Uri.EscapeDataString(name));
        ClickAndWaitForNewPage(RowWith("dancers-table", name).FindElement(By.LinkText("Деталі")));
        Wait.Until(d => d.FindElement(By.Id("dancer-name")).Text == name);
    }

    protected void RegisterOnOpenedCompetition(string dancerName, string clubName)
    {
        Choose("dancer-select", $"{dancerName} ({clubName})");
        ClickById("register-button");
    }

    protected static DateTime Today => DateTime.Today;
}
