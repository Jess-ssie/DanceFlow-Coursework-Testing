using DanceFlow.Web.Models;

namespace DanceFlow.Web.Data.Repositories;

public interface IDancerRepository
{
    List<Dancer> GetAll();
    Dancer? GetById(int id);
    List<Dancer> GetByIds(IEnumerable<int> ids);
    List<Dancer> GetByClubId(int clubId);
    int CountByClubId(int clubId);
    void Add(Dancer dancer);
    bool Update(Dancer dancer);
    bool Delete(int id);
}
