using DanceFlow.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace DanceFlow.Web.Data.Repositories;

public class RegistrationRepository(DanceFlowDbContext context) : IRegistrationRepository
{
    public List<int> GetDancerIdsByCompetitionId(int competitionId) =>
        context
            .Registrations.Where(r => r.CompetitionId == competitionId)
            .Select(r => r.DancerId)
            .ToList();

    public List<int> GetCompetitionIdsByDancerId(int dancerId) =>
        context
            .Registrations.Where(r => r.DancerId == dancerId)
            .Select(r => r.CompetitionId)
            .ToList();

    public int CountByCompetitionId(int competitionId) =>
        context.Registrations.Count(r => r.CompetitionId == competitionId);

    public Dictionary<int, int> CountByCompetition() =>
        context
            .Registrations.GroupBy(r => r.CompetitionId)
            .Select(g => new { CompetitionId = g.Key, Count = g.Count() })
            .ToDictionary(x => x.CompetitionId, x => x.Count);

    public bool Exists(int competitionId, int dancerId) =>
        context.Registrations.Any(r => r.CompetitionId == competitionId && r.DancerId == dancerId);

    public void Add(Registration registration)
    {
        context.Registrations.Add(registration);
        context.SaveChanges();
    }

    public bool Delete(int competitionId, int dancerId) =>
        context
            .Registrations.Where(r => r.CompetitionId == competitionId && r.DancerId == dancerId)
            .ExecuteDelete() > 0;
}
