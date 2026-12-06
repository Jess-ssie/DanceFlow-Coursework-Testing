using DanceFlow.Web.Models;

namespace DanceFlow.Web.Data.Repositories;

public interface IRegistrationRepository
{
    List<int> GetDancerIdsByCompetitionId(int competitionId);
    List<int> GetCompetitionIdsByDancerId(int dancerId);
    int CountByCompetitionId(int competitionId);
    Dictionary<int, int> CountByCompetition();
    bool Exists(int competitionId, int dancerId);
    void Add(Registration registration);
    bool Delete(int competitionId, int dancerId);
}
