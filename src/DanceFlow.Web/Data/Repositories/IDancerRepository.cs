using DanceFlow.Web.Models;

namespace DanceFlow.Web.Data.Repositories;

public interface IDancerRepository
{
    List<Dancer> GetAll();
    Dancer? GetById(int id);
    List<Dancer> GetByIds(IEnumerable<int> ids);
    void Add(Dancer dancer);
    bool Update(Dancer dancer);
    bool Delete(int id);
}
