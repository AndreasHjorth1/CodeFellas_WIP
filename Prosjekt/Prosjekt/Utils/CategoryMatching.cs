using Prosjekt.Models.Enums;

namespace Prosjekt.Utils
{
    /// <summary>
    /// Oversetter mellom behovskategorier og ressurskategorier.
    /// Midlertidig løsning til de to listene eventuelt slås sammen.
    /// </summary>
    public static class CategoryMatching
    {
        private static readonly Dictionary<NeedType, ResourceType[]> Map = new()
        {
            [NeedType.Food] = [ResourceType.Provision],
            [NeedType.Medicine] = [ResourceType.Provision],
            [NeedType.Transport] = [ResourceType.Vehicle],
            [NeedType.PowerGenerator] = [ResourceType.Tool],
            [NeedType.SnowRemoval] = [ResourceType.Vehicle, ResourceType.Tool],
            [NeedType.SandGravel] = [ResourceType.Materials],
            [NeedType.Machinery] = [ResourceType.Tool, ResourceType.Vehicle],
            [NeedType.Evacuation] = [ResourceType.Vehicle],
            [NeedType.Communication] = [ResourceType.Tool],
            [NeedType.Personnel] = [ResourceType.Competence],
        };

        /// <summary>
        /// Ressurskategoriene som kan dekke behovstypen. Typer uten oppføring, som Annet, kan dekkes av alle.
        /// </summary>
        public static ResourceType[] MatchingResources(NeedType needType)
            => Map.TryGetValue(needType, out var types)
                ? types
                : Enum.GetValues<ResourceType>();
    }
}
