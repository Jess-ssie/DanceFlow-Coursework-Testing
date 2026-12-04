using System.ComponentModel.DataAnnotations;

namespace DanceFlow.Web.ViewModels;

public class ClubFormModel
{
    [Display(Name = "Назва")]
    public string? Name { get; set; }

    [Display(Name = "Місто")]
    public string? City { get; set; }
}
