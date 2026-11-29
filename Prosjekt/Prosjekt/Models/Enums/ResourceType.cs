using System.ComponentModel.DataAnnotations;

namespace Prosjekt.Models.Enums;

/// <summary>
/// Rekkefølgen må stemme med resourceTypes i wwwroot/js/map-symbols.js.
/// </summary>
public enum ResourceType
{
    [Display(Name = "Annet")]
    Other = 0,
    [Display(Name = "Provisjon")]
    Provision,
    [Display(Name = "Klær")]
    Clothing,
    [Display(Name = "Verktøy")]
    Tool,
    [Display(Name = "Kjøretøy")]
    Vehicle,
    [Display(Name = "Materialer")]
    Materials,
    [Display(Name = "Kompetanse")]
    Competence,
}
