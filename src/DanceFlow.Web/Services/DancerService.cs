using DanceFlow.Web.Data.Repositories;
using DanceFlow.Web.Models;
using DanceFlow.Web.ViewModels;
using FluentValidation;

namespace DanceFlow.Web.Services;

public class DancerService(
    IDancerRepository dancers,
    IClubRepository clubs,
    IValidator<DancerFormModel> validator
) : IDancerService
{
    public List<Dancer> GetAll() => dancers.GetAll();

    public Dancer? GetById(int id) => dancers.GetById(id);

    public List<Dancer> Search(string? query)
    {
        var all = dancers.GetAll();
        if (string.IsNullOrWhiteSpace(query))
        {
            return all;
        }

        var text = query.Trim();
        return all.Where(d =>
                d.Name.Contains(text, StringComparison.OrdinalIgnoreCase)
                || (d.Club?.Name.Contains(text, StringComparison.OrdinalIgnoreCase) ?? false)
            )
            .ToList();
    }

    public OperationResult Create(DancerFormModel form)
    {
        var error = Validate(form);
        if (error is not null)
        {
            return error;
        }

        dancers.Add(ToEntity(form));
        return OperationResult.Success();
    }

    public OperationResult Update(int id, DancerFormModel form)
    {
        var error = Validate(form);
        if (error is not null)
        {
            return error;
        }

        var dancer = ToEntity(form);
        dancer.Id = id;
        return dancers.Update(dancer) ? OperationResult.Success() : OperationResult.NotFound();
    }

    public bool Delete(int id) => dancers.Delete(id);

    private OperationResult? Validate(DancerFormModel form)
    {
        ArgumentNullException.ThrowIfNull(form);

        var validation = validator.Validate(form);
        if (!validation.IsValid)
        {
            return OperationResult.Fail(
                validation.Errors.Select(e => new OperationError(e.PropertyName, e.ErrorMessage))
            );
        }

        if (clubs.GetById(form.ClubId!.Value) is null)
        {
            return OperationResult.Fail(nameof(DancerFormModel.ClubId), "Обраний клуб не існує.");
        }

        return null;
    }

    private static Dancer ToEntity(DancerFormModel form) =>
        new()
        {
            Name = form.Name!.Trim(),
            Age = form.Age!.Value,
            ClubId = form.ClubId!.Value,
        };
}
