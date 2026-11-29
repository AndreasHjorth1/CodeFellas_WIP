using System.ComponentModel.DataAnnotations;

namespace Prosjekt.Models.Enums;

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
