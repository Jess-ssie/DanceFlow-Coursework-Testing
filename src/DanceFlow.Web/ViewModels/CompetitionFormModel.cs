using System.ComponentModel.DataAnnotations;

namespace DanceFlow.Web.ViewModels;

public class CompetitionFormModel
{
    [Display(Name = "Назва")]
    public string? Name { get; set; }

    [Display(Name = "Дата проведення")]
    [DataType(DataType.Date)]
    public DateTime? Date { get; set; }

    [Display(Name = "Місце проведення")]
    public string? Location { get; set; }

    [Display(Name = "Максимальна кількість учасників")]
    public int? MaxParticipants { get; set; }
}
