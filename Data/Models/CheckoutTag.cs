namespace CardCollector.Data.Models
{
    /// <summary>A user-defined label for grouping checked-out cards (e.g. "Staples" or a strategy name).</summary>
    public class CheckoutTag
    {
        /// <summary>The checkouts carrying this tag; not loaded unless a query includes it.</summary>
        public ICollection<CheckedOutCardTag> CheckedOutCards { get; set; } = [];

        public DateTime DateCreated { get; set; }

        public DateTime DateModified { get; set; }

        public int ID { get; set; }

        /// <summary>Unique, ignoring case.</summary>
        public string Name { get; set; } = string.Empty;
    }
}
