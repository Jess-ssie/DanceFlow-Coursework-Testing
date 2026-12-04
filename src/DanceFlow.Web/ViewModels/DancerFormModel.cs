using System.ComponentModel.DataAnnotations;

namespace DanceFlow.Web.ViewModels;

public class DancerFormModel
{
    [Display(Name = "Ім'я")]
    public string? Name { get; set; }

    [Display(Name = "Вік")]
    public int? Age { get; set; }

    [Display(Name = "Клуб")]
    public string? Club { get; set; }
}
