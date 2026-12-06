using DanceFlow.Web.Data.Repositories;
using DanceFlow.Web.Models;
using DanceFlow.Web.ViewModels;
using FluentValidation;

namespace DanceFlow.Web.Services;

public class ClubService(
    IClubRepository clubs,
    IDancerRepository dancers,
    IValidator<ClubFormModel> validator
) : IClubService
{
    public List<Club> GetAll() => clubs.GetAll();

    public Club? GetById(int id) => clubs.GetById(id);

    public List<Dancer> GetDancers(int clubId) => dancers.GetByClubId(clubId);

    public OperationResult Create(ClubFormModel form)
    {
        ArgumentNullException.ThrowIfNull(form);

        var validation = validator.Validate(form);
        if (!validation.IsValid)
        {
            return OperationResult.Fail(
                validation.Errors.Select(e => new OperationError(e.PropertyName, e.ErrorMessage))
            );
        }

        var club = ToEntity(form);
        if (IsDuplicate(club))
        {
            return DuplicateError();
        }

        clubs.Add(club);
        return OperationResult.Success();
    }

    public OperationResult Update(int id, ClubFormModel form)
    {
        ArgumentNullException.ThrowIfNull(form);

        var validation = validator.Validate(form);
        if (!validation.IsValid)
        {
            return OperationResult.Fail(
                validation.Errors.Select(e => new OperationError(e.PropertyName, e.ErrorMessage))
            );
        }

        var club = ToEntity(form);
        club.Id = id;
        if (IsDuplicate(club))
        {
            return DuplicateError();
        }

        return clubs.Update(club) ? OperationResult.Success() : OperationResult.NotFound();
    }

    public OperationResult Delete(int id)
    {
        if (clubs.GetById(id) is null)
        {
            return OperationResult.NotFound();
        }

        var dancerCount = dancers.CountByClubId(id);
        if (dancerCount > 0)
        {
            return OperationResult.Fail(
                string.Empty,
                $"Не можна видалити клуб, у якому є танцюристи ({dancerCount})."
            );
        }

        clubs.Delete(id);
        return OperationResult.Success();
    }

    private bool IsDuplicate(Club club) =>
        clubs
            .GetAll()
            .Any(existing =>
                existing.Id != club.Id
                && string.Equals(existing.Name, club.Name, StringComparison.OrdinalIgnoreCase)
                && string.Equals(existing.City, club.City, StringComparison.OrdinalIgnoreCase)
            );

    private static OperationResult DuplicateError() =>
        OperationResult.Fail(
            nameof(ClubFormModel.Name),
            "Клуб з такою назвою в цьому місті вже існує."
        );

    private static Club ToEntity(ClubFormModel form) =>
        new() { Name = form.Name!.Trim(), City = form.City!.Trim() };
}
