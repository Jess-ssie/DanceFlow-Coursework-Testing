using DanceFlow.Web.Models;

namespace DanceFlow.Web.ViewModels;

public class ClubDetailsViewModel
{
    public required Club Club { get; init; }
    public required List<Dancer> Dancers { get; init; }
}
