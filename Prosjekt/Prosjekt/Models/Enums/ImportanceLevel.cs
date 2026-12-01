using System.ComponentModel.DataAnnotations;

namespace Prosjekt.Models.Enums;

public enum ImportanceLevel
{
    [Display(Name = "Ikke valgt")]
    Undefined = 0,
    [Display(Name = "Akutt behov")]
    Acute,
    [Display(Name = "Planlagt behov")]
    Planned,
}
