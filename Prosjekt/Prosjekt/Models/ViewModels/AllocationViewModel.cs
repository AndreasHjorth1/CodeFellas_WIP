namespace Prosjekt.Models.ViewModels
{
    public class AllocationViewModel
    {
        public int Id { get; init; }

        public string ResourceName { get; init; } = string.Empty;

        public int Quantity { get; init; }
    }
}
