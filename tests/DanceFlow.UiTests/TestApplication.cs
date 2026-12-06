using System.Diagnostics;
using NUnit.Framework;

namespace DanceFlow.UiTests;

/// <summary>
/// Запускає веб-застосунок DanceFlow з окремою тестовою базою даних перед усіма UI-тестами і зупиняє його після них.
/// </summary>
[SetUpFixture]
public class TestApplication
{
    public const string HomeUrl = "http://localhost:5299";

    private static Process? _process;

    public static string DatabasePath { get; private set; } = null!;

    [OneTimeSetUp]
    public void StartApplication()
    {
        DatabasePath = Path.Combine(
            TestContext.CurrentContext.WorkDirectory,
            "danceflow-uitests.db"
        );
        DeleteDatabase();

        var projectDirectory = Path.Combine(FindSolutionDirectory(), "src", "DanceFlow.Web");
        var configuration = AppContext.BaseDirectory.Contains(
            $"{Path.DirectorySeparatorChar}Release{Path.DirectorySeparatorChar}"
        )
            ? "Release"
            : "Debug";

        var startInfo = new ProcessStartInfo(
            "dotnet",
            $"run --no-build --no-launch-profile -c {configuration} --urls {HomeUrl}"
        )
        {
            WorkingDirectory = projectDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        startInfo.Environment["ConnectionStrings__DanceFlow"] = $"Data Source={DatabasePath}";

        _process = Process.Start(startInfo)!;
        _process.OutputDataReceived += (_, _) => { };
        _process.ErrorDataReceived += (_, _) => { };
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();

        WaitUntilApplicationResponds();
    }

    [OneTimeTearDown]
    public void StopApplication()
    {
        if (_process is { HasExited: false })
        {
            _process.Kill(entireProcessTree: true);
            _process.WaitForExit(10_000);
        }

        _process?.Dispose();
        DeleteDatabase();
    }

    private static void WaitUntilApplicationResponds()
    {
        using var client = new HttpClient();
        var deadline = DateTime.Now.AddSeconds(60);
        while (DateTime.Now < deadline)
        {
            try
            {
                if (client.GetAsync(HomeUrl).Result.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (AggregateException) { }

            Thread.Sleep(500);
        }

        throw new InvalidOperationException(
            $"Застосунок не запустився за адресою {HomeUrl} протягом 60 секунд."
        );
    }

    private static string FindSolutionDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (
            directory is not null && !File.Exists(Path.Combine(directory.FullName, "DanceFlow.sln"))
        )
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new DirectoryNotFoundException("Не знайдено папку з DanceFlow.sln.");
    }

    private static void DeleteDatabase()
    {
        foreach (var suffix in new[] { "", "-shm", "-wal" })
        {
            File.Delete(DatabasePath + suffix);
        }
    }
}
