using System.ComponentModel.DataAnnotations;

namespace Prosjekt.Models.Enums;

/// <summary>
/// Undefined er default, så et behov blir aldri akutt eller planlagt uten at noen har valgt det.
/// </summary>
public enum ImportanceLevel
{
    [Display(Name = "Ikke valgt")]
    Undefined = 0,
    [Display(Name = "Akutt behov")]
    Acute,
    [Display(Name = "Planlagt behov")]
    Planned,
}
