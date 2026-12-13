using DanceFlow.Web.Models;
using DanceFlow.Web.ViewModels;

namespace DanceFlow.Web.Services;

public interface ICompetitionService
{
    List<Competition> GetAll();
    Competition? GetById(int id);
    List<CompetitionListItem> GetListItems(string? query);
    List<CompetitionListItem> GetUpcoming(int count);
    RegistrationStatus GetRegistrationStatus(Competition competition, int registeredCount);
    OperationResult Create(CompetitionFormModel form);
    OperationResult Update(int id, CompetitionFormModel form);
    bool Delete(int id);
}
