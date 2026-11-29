using System.ComponentModel.DataAnnotations;

namespace Prosjekt.Models.ViewModels.ResourceType
{
    public record ClothingViewModel : ResourceViewModel
    {
        public enum ClothingSize
        {
            [Display(Name = "Ikke valgt")]
            Undefined = 0,
            XS,
            S,
            M,
            L,
            XL,
            XXL
        }

        [Display(Name = "Størrelse")]
        public ClothingSize Size { get; init; } = ClothingSize.M;

        public ClothingViewModel()
        {
            Category = ResourceType.Clothing;
        }
    }
}