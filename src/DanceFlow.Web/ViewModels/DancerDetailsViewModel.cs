using DanceFlow.Web.Models;

namespace DanceFlow.Web.ViewModels;

public class DancerDetailsViewModel
{
    public required Dancer Dancer { get; init; }
    public required List<Competition> Competitions { get; init; }
}
