using DanceFlow.Web.Data.Repositories;
using DanceFlow.Web.Models;
using DanceFlow.Web.Options;
using DanceFlow.Web.ViewModels;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace DanceFlow.Web.Services;

public class CompetitionService(
    ICompetitionRepository competitions,
    IRegistrationRepository registrations,
    IValidator<CompetitionFormModel> validator,
    IOptions<CompetitionOptions> options,
    TimeProvider timeProvider
) : ICompetitionService
{
    public List<Competition> GetAll() => competitions.GetAll();

    public Competition? GetById(int id) => competitions.GetById(id);

    public List<Competition> Search(string? query)
    {
        var all = competitions.GetAll();
        if (string.IsNullOrWhiteSpace(query))
        {
            return all;
        }

        var text = query.Trim();
        return all.Where(c =>
                c.Name.Contains(text, StringComparison.OrdinalIgnoreCase)
                || c.Location.Contains(text, StringComparison.OrdinalIgnoreCase)
            )
            .ToList();
    }

    public List<CompetitionListItem> GetListItems(string? query) => ToListItems(Search(query));

    public List<CompetitionListItem> GetUpcoming(int count)
    {
        var today = Today;
        var upcoming = competitions
            .GetAll()
            .Where(c => c.Date.Date >= today)
            .OrderBy(c => c.Date)
            .Take(count)
            .ToList();
        return ToListItems(upcoming);
    }

    public RegistrationStatus GetRegistrationStatus(Competition competition, int registeredCount) =>
        RegistrationRules.GetStatus(
            competition,
            registeredCount,
            Today,
            options.Value.RegistrationClosesDaysBeforeCompetition
        );

    private DateTime Today => timeProvider.GetLocalNow().Date;

    private List<CompetitionListItem> ToListItems(List<Competition> list)
    {
        var counts = registrations.CountByCompetition();
        return list.Select(c =>
            {
                var registered = counts.GetValueOrDefault(c.Id);
                return new CompetitionListItem
                {
                    Competition = c,
                    RegisteredCount = registered,
                    Status = GetRegistrationStatus(c, registered),
                };
            })
            .ToList();
    }

    public OperationResult Create(CompetitionFormModel form)
    {
        ArgumentNullException.ThrowIfNull(form);

        var validation = validator.Validate(form);
        if (!validation.IsValid)
        {
            return OperationResult.Fail(
                validation.Errors.Select(e => new OperationError(e.PropertyName, e.ErrorMessage))
            );
        }

        var competition = ToEntity(form);
        if (IsDuplicate(competition))
        {
            return DuplicateError();
        }

        var dateError = GetDateError(competition.Date);
        if (dateError is not null)
        {
            return OperationResult.Fail(nameof(CompetitionFormModel.Date), dateError);
        }

        competitions.Add(competition);
        return OperationResult.Success();
    }

    public OperationResult Update(int id, CompetitionFormModel form)
    {
        ArgumentNullException.ThrowIfNull(form);

        var validation = validator.Validate(form);
        if (!validation.IsValid)
        {
            return OperationResult.Fail(
                validation.Errors.Select(e => new OperationError(e.PropertyName, e.ErrorMessage))
            );
        }

        var existing = competitions.GetById(id);
        if (existing is null)
        {
            return OperationResult.NotFound();
        }

        var updated = ToEntity(form);
        updated.Id = id;
        if (IsDuplicate(updated))
        {
            return DuplicateError();
        }

        if (existing.Date.Date != updated.Date.Date)
        {
            var dateError = GetDateError(updated.Date);
            if (dateError is not null)
            {
                return OperationResult.Fail(nameof(CompetitionFormModel.Date), dateError);
            }

            var busyParticipants = CountParticipantsBusyOn(id, updated.Date);
            if (busyParticipants > 0)
            {
                return OperationResult.Fail(
                    nameof(CompetitionFormModel.Date),
                    $"Неможливо змінити дату: учасники вже зареєстровані на інші змагання цього дня ({busyParticipants})."
                );
            }
        }

        var registeredCount = registrations.CountByCompetitionId(id);
        if (updated.MaxParticipants < registeredCount)
        {
            return OperationResult.Fail(
                nameof(CompetitionFormModel.MaxParticipants),
                $"Ліміт не може бути меншим за кількість уже зареєстрованих учасників ({registeredCount})."
            );
        }

        return competitions.Update(updated)
            ? OperationResult.Success()
            : OperationResult.NotFound();
    }

    public bool Delete(int id) => competitions.Delete(id);

    private bool IsDuplicate(Competition competition) =>
        competitions
            .GetAll()
            .Any(other =>
                other.Id != competition.Id
                && other.Date.Date == competition.Date.Date
                && string.Equals(other.Name, competition.Name, StringComparison.OrdinalIgnoreCase)
            );

    private int CountParticipantsBusyOn(int competitionId, DateTime date) =>
        registrations
            .GetDancerIdsByCompetitionId(competitionId)
            .Count(dancerId =>
                competitions
                    .GetByIds(registrations.GetCompetitionIdsByDancerId(dancerId))
                    .Any(c => c.Id != competitionId && c.Date.Date == date.Date)
            );

    private static OperationResult DuplicateError() =>
        OperationResult.Fail(
            nameof(CompetitionFormModel.Name),
            "Змагання з такою назвою на цю дату вже існує."
        );

    private string? GetDateError(DateTime date)
    {
        var settings = options.Value;
        var today = timeProvider.GetLocalNow().Date;
        var daysUntilCompetition = (date.Date - today).Days;

        if (daysUntilCompetition < 0)
        {
            return settings.AllowPastCompetitions
                ? null
                : "Створювати змагання з датою в минулому заборонено.";
        }

        if (daysUntilCompetition < settings.MinCompetitionAdvanceDays)
        {
            return $"Змагання потрібно планувати щонайменше за {settings.MinCompetitionAdvanceDays} дн. до проведення.";
        }

        return null;
    }

    private static Competition ToEntity(CompetitionFormModel form) =>
        new()
        {
            Name = form.Name!.Trim(),
            Date = form.Date!.Value.Date,
            Location = form.Location!.Trim(),
            MaxParticipants = form.MaxParticipants!.Value,
        };
}
