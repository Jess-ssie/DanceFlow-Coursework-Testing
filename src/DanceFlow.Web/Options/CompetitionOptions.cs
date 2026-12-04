namespace DanceFlow.Web.Options;

public class CompetitionOptions
{
    public bool AllowPastCompetitions { get; set; } = false;

    public int MinCompetitionAdvanceDays { get; set; } = 7;

    public int RegistrationClosesDaysBeforeCompetition { get; set; } = 3;
}
