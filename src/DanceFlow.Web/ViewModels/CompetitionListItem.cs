using DanceFlow.Web.Models;

namespace DanceFlow.Web.ViewModels;

public class CompetitionListItem
{
    public required Competition Competition { get; init; }
    public required int RegisteredCount { get; init; }
    public required RegistrationStatus Status { get; init; }

    public int FreePlaces => Math.Max(Competition.MaxParticipants - RegisteredCount, 0);
}
