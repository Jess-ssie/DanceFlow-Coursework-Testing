using DanceFlow.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace DanceFlow.Web.Data.Repositories;

public class CompetitionRepository(DanceFlowDbContext context) : ICompetitionRepository
{
    public List<Competition> GetAll() =>
        context.Competitions.AsNoTracking().OrderBy(c => c.Date).ThenBy(c => c.Name).ToList();

    public Competition? GetById(int id) =>
        context.Competitions.AsNoTracking().FirstOrDefault(c => c.Id == id);

    public List<Competition> GetByIds(IEnumerable<int> ids) =>
        context
            .Competitions.AsNoTracking()
            .Where(c => ids.Contains(c.Id))
            .OrderBy(c => c.Date)
            .ToList();

    public void Add(Competition competition)
    {
        context.Competitions.Add(competition);
        context.SaveChanges();
    }

    public bool Update(Competition competition)
    {
        var existing = context.Competitions.Find(competition.Id);
        if (existing is null)
        {
            return false;
        }

        existing.Name = competition.Name;
        existing.Date = competition.Date;
        existing.Location = competition.Location;
        existing.MaxParticipants = competition.MaxParticipants;
        context.SaveChanges();
        return true;
    }

    public bool Delete(int id) => context.Competitions.Where(c => c.Id == id).ExecuteDelete() > 0;
}
