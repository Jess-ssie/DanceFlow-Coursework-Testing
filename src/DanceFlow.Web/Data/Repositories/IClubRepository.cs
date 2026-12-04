using DanceFlow.Web.Models;

namespace DanceFlow.Web.Data.Repositories;

public interface IClubRepository
{
    List<Club> GetAll();
    Club? GetById(int id);
    void Add(Club club);
    bool Update(Club club);
    bool Delete(int id);
}
