using DanceFlow.Web.Data.Repositories;
using DanceFlow.Web.Models;
using DanceFlow.Web.Options;
using Microsoft.Extensions.Options;

namespace DanceFlow.Web.Services;

public class RegistrationService(
    IRegistrationRepository registrations,
    ICompetitionRepository competitions,
    IDancerRepository dancers,
    IOptions<CompetitionOptions> options,
    TimeProvider timeProvider
) : IRegistrationService
{
    public List<Dancer> GetParticipants(int competitionId) =>
        dancers.GetByIds(registrations.GetDancerIdsByCompetitionId(competitionId));

    public List<Dancer> GetAvailableDancers(int competitionId)
    {
        var registeredIds = registrations.GetDancerIdsByCompetitionId(competitionId);
        return dancers.GetAll().Where(d => !registeredIds.Contains(d.Id)).ToList();
    }

    public List<Competition> GetCompetitionsOfDancer(int dancerId) =>
        competitions.GetByIds(registrations.GetCompetitionIdsByDancerId(dancerId));

    public OperationResult Register(int competitionId, int dancerId)
    {
        var competition = competitions.GetById(competitionId);
        if (competition is null || dancers.GetById(dancerId) is null)
        {
            return OperationResult.Fail(string.Empty, "Змагання або танцюриста не знайдено.");
        }

        var closingDays = options.Value.RegistrationClosesDaysBeforeCompetition;
        if (RegistrationRules.IsClosed(competition, timeProvider.GetLocalNow().Date, closingDays))
        {
            return OperationResult.Fail(
                string.Empty,
                $"Реєстрація закривається за {closingDays} дн. до початку змагання."
            );
        }

        if (registrations.Exists(competitionId, dancerId))
        {
            return OperationResult.Fail(
                string.Empty,
                "Танцюрист уже зареєстрований на це змагання."
            );
        }

        var sameDayCompetition = competitions
            .GetByIds(registrations.GetCompetitionIdsByDancerId(dancerId))
            .FirstOrDefault(c => c.Id != competitionId && c.Date.Date == competition.Date.Date);
        if (sameDayCompetition is not null)
        {
            return OperationResult.Fail(
                string.Empty,
                $"Танцюрист уже зареєстрований на інше змагання цього дня: «{sameDayCompetition.Name}»."
            );
        }

        if (
            RegistrationRules.IsFull(competition, registrations.CountByCompetitionId(competitionId))
        )
        {
            return OperationResult.Fail(
                string.Empty,
                $"Досягнуто ліміту учасників ({competition.MaxParticipants})."
            );
        }

        registrations.Add(new Registration { CompetitionId = competitionId, DancerId = dancerId });
        return OperationResult.Success();
    }

    public OperationResult Cancel(int competitionId, int dancerId) =>
        registrations.Delete(competitionId, dancerId)
            ? OperationResult.Success()
            : OperationResult.NotFound();
}
