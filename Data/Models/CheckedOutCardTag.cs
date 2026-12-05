namespace CardCollector.Data.Models
{
    /// <summary>Links a checkout to one of its tags. A checkout with no links is untagged.</summary>
    public class CheckedOutCardTag
    {
        public CheckedOutCard? CheckedOutCard { get; set; }

        public int CheckedOutCardID { get; set; }

        public CheckoutTag? CheckoutTag { get; set; }

        public int CheckoutTagID { get; set; }

        public DateTime DateCreated { get; set; }
    }
}
