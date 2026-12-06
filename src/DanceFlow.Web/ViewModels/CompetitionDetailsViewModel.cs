using DanceFlow.Web.Models;

namespace DanceFlow.Web.ViewModels;

public class CompetitionDetailsViewModel
{
    public required Competition Competition { get; init; }
    public required List<Dancer> Participants { get; init; }
    public required List<Dancer> AvailableDancers { get; init; }
    public required RegistrationStatus Status { get; init; }
}
