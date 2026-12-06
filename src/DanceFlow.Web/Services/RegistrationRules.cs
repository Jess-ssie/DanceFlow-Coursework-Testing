using DanceFlow.Web.Models;

namespace DanceFlow.Web.Services;

public static class RegistrationRules
{
    public static bool IsClosed(Competition competition, DateTime today, int closingDays) =>
        (competition.Date.Date - today.Date).Days <= closingDays;

    public static bool IsFull(Competition competition, int registeredCount) =>
        registeredCount >= competition.MaxParticipants;

    public static RegistrationStatus GetStatus(
        Competition competition,
        int registeredCount,
        DateTime today,
        int closingDays
    )
    {
        if (competition.Date.Date < today.Date)
        {
            return RegistrationStatus.Finished;
        }

        if (IsClosed(competition, today, closingDays))
        {
            return RegistrationStatus.Closed;
        }

        return IsFull(competition, registeredCount)
            ? RegistrationStatus.Full
            : RegistrationStatus.Open;
    }
}
