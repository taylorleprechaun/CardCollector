using CardCollector.Models;

namespace CardCollector.ViewModels
{
    /// <summary>The Manage Tags modal's tag list, loaded each time the modal opens.</summary>
    public sealed class ManageTagsViewModel
    {
        /// <summary>The page's current filters, carried on every form so the redirect keeps them.</summary>
        public required string FilterParams { get; init; }

        public required IReadOnlyList<CheckoutTagSummary> Tags { get; init; }
    }
}
