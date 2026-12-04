using DanceFlow.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace DanceFlow.Web.Data.Repositories;

public class ClubRepository(DanceFlowDbContext context) : IClubRepository
{
    public List<Club> GetAll() =>
        context.Clubs.AsNoTracking().OrderBy(c => c.Name).ThenBy(c => c.City).ToList();

    public Club? GetById(int id) =>
        context.Clubs.AsNoTracking().FirstOrDefault(c => c.Id == id);

    public void Add(Club club)
    {
        context.Clubs.Add(club);
        context.SaveChanges();
    }

    public bool Update(Club club)
    {
        var existing = context.Clubs.Find(club.Id);
        if (existing is null)
        {
            return false;
        }

        existing.Name = club.Name;
        existing.City = club.City;
        context.SaveChanges();
        return true;
    }

    public bool Delete(int id) => context.Clubs.Where(c => c.Id == id).ExecuteDelete() > 0;
}
