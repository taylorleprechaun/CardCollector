namespace CardCollector.Models
{
    /// <summary>A checkout tag with the number of checked-out printings carrying it.</summary>
    public sealed record CheckoutTagSummary(int ID, string Name, int CardCount);
}
