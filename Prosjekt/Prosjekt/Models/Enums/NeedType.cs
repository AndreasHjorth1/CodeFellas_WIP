using System.ComponentModel.DataAnnotations;

namespace Prosjekt.Models.Enums;

/// <summary>
/// Rekkefølgen må stemme med needTypes i wwwroot/js/map-symbols.js.
/// </summary>
public enum NeedType
{
    [Display(Name = "Annet")]
    Other = 0,

    [Display(Name = "Mat/Vann")]
    Food,

    [Display(Name = "Medisiner")]
    Medicine,

    [Display(Name = "Transport")]
    Transport,

    [Display(Name = "Strøm/aggregat")]
    PowerGenerator,

    [Display(Name = "Snørydding")]
    SnowRemoval,

    [Display(Name = "Sand/grus")]
    SandGravel,

    [Display(Name = "Maskiner")]
    Machinery,

    [Display(Name = "Evakuering")]
    Evacuation,

    [Display(Name = "Samband")]
    Communication,

    [Display(Name = "Mannskap")]
    Personnel
}
