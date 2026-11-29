using System.ComponentModel.DataAnnotations;

namespace Prosjekt.Models.ViewModels.ResourceType
{
    public record ToolViewModel : ResourceViewModel
    {
        public enum ToolType
        {
            [Display(Name = "Annet")]
            Other = 0,
            [Display(Name = "Håndverktøy")]
            HandTool,
            [Display(Name = "Elektroverktøy")]
            PowerTool,
            [Display(Name = "Hageverktøy")]
            GardenTool,
            [Display(Name = "Måleverktøy")]
            MeasuringTool
        }

        [Display(Name = "Verktøystype")]
        public ToolType Type { get; init; } = ToolType.HandTool;

        public ToolViewModel()
        {
            Category = ResourceType.Tool;
        }
    }
}