using DanceFlow.Web.Models;
using DanceFlow.Web.ViewModels;

namespace DanceFlow.Web.Services;

public interface IDancerService
{
    List<Dancer> GetAll();
    Dancer? GetById(int id);
    List<Dancer> Search(string? query);
    OperationResult Create(DancerFormModel form);
    OperationResult Update(int id, DancerFormModel form);
    bool Delete(int id);
}
