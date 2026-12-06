using DanceFlow.Web.Data;
using DanceFlow.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace DanceFlow.UiTests;

/// <summary>
/// Підготовка тестових даних напряму в тестовій базі для сценаріїв, які неможливо створити через інтерфейс.
/// </summary>
public static class TestDatabase
{
    public static void AddCompetition(
        string name,
        DateTime date,
        string location,
        int maxParticipants
    )
    {
        var options = new DbContextOptionsBuilder<DanceFlowDbContext>()
            .UseSqlite($"Data Source={TestApplication.DatabasePath};Pooling=False")
            .Options;

        using var context = new DanceFlowDbContext(options);
        context.Competitions.Add(
            new Competition
            {
                Name = name,
                Date = date.Date,
                Location = location,
                MaxParticipants = maxParticipants,
            }
        );
        context.SaveChanges();
    }
}
