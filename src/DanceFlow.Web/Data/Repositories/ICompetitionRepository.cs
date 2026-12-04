using DanceFlow.Web.Models;

namespace DanceFlow.Web.Data.Repositories;

public interface ICompetitionRepository
{
    List<Competition> GetAll();
    Competition? GetById(int id);
    List<Competition> GetByIds(IEnumerable<int> ids);
    void Add(Competition competition);
    bool Update(Competition competition);
    bool Delete(int id);
}
