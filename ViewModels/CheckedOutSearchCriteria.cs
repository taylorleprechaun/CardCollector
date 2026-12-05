namespace CardCollector.ViewModels
{
    public sealed class CheckedOutSearchCriteria : SearchCriteria
    {
        /// <summary>When set, only checkouts carrying this tag match.</summary>
        public int? TagID { get; set; }

        /// <summary>When true, only checkouts with no tags match; takes precedence over <see cref="TagID"/>.</summary>
        public bool Untagged { get; set; }
    }
}
