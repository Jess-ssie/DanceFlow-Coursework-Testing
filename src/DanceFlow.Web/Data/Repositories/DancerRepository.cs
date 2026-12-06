using DanceFlow.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace DanceFlow.Web.Data.Repositories;

public class DancerRepository(DanceFlowDbContext context) : IDancerRepository
{
    private IQueryable<Dancer> DancersWithClub =>
        context.Dancers.AsNoTracking().Include(d => d.Club);

    public List<Dancer> GetAll() => DancersWithClub.OrderBy(d => d.Name).ToList();

    public Dancer? GetById(int id) => DancersWithClub.FirstOrDefault(d => d.Id == id);

    public List<Dancer> GetByIds(IEnumerable<int> ids) =>
        DancersWithClub.Where(d => ids.Contains(d.Id)).OrderBy(d => d.Name).ToList();

    public List<Dancer> GetByClubId(int clubId) =>
        DancersWithClub.Where(d => d.ClubId == clubId).OrderBy(d => d.Name).ToList();

    public int CountByClubId(int clubId) => context.Dancers.Count(d => d.ClubId == clubId);

    public void Add(Dancer dancer)
    {
        context.Dancers.Add(dancer);
        context.SaveChanges();
    }

    public bool Update(Dancer dancer)
    {
        var existing = context.Dancers.Find(dancer.Id);
        if (existing is null)
        {
            return false;
        }

        existing.Name = dancer.Name;
        existing.Age = dancer.Age;
        existing.ClubId = dancer.ClubId;
        context.SaveChanges();
        return true;
    }

    public bool Delete(int id) => context.Dancers.Where(d => d.Id == id).ExecuteDelete() > 0;
}
