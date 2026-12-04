namespace DanceFlow.Web.Models;

public class Dancer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Age { get; set; }
    public int ClubId { get; set; }
    public Club? Club { get; set; }
}
