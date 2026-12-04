using DanceFlow.Web.Models;

namespace DanceFlow.Web.Services;

public interface IRegistrationService
{
    List<Dancer> GetParticipants(int competitionId);
    List<Dancer> GetAvailableDancers(int competitionId);
    List<Competition> GetCompetitionsOfDancer(int dancerId);
    OperationResult Register(int competitionId, int dancerId);
    OperationResult Cancel(int competitionId, int dancerId);
}
