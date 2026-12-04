using DanceFlow.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace DanceFlow.Web.Data.Repositories;

public class DancerRepository(DanceFlowDbContext context) : IDancerRepository
{
    public List<Dancer> GetAll() =>
        context.Dancers.AsNoTracking().OrderBy(d => d.Name).ToList();

    public Dancer? GetById(int id) =>
        context.Dancers.AsNoTracking().FirstOrDefault(d => d.Id == id);

    public List<Dancer> GetByIds(IEnumerable<int> ids) =>
        context.Dancers.AsNoTracking().Where(d => ids.Contains(d.Id)).OrderBy(d => d.Name).ToList();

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
        existing.Club = dancer.Club;
        context.SaveChanges();
        return true;
    }

    public bool Delete(int id) => context.Dancers.Where(d => d.Id == id).ExecuteDelete() > 0;
}
