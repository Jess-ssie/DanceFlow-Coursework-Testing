using DanceFlow.Web.Models;
using DanceFlow.Web.ViewModels;

namespace DanceFlow.Web.Services;

public interface IClubService
{
    List<Club> GetAll();
    Club? GetById(int id);
    List<Dancer> GetDancers(int clubId);
    OperationResult Create(ClubFormModel form);
    OperationResult Update(int id, ClubFormModel form);
    OperationResult Delete(int id);
}
