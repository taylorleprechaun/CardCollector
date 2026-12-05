namespace CardCollector.ViewModels
{
    public sealed class CheckedOutCardViewModel : CardPrinting
    {
        public DateTime CheckedOutDate { get; init; }

        public int CheckedOutQuantity { get; init; }

        /// <summary>The checkout's tags, sorted by name; empty means untagged.</summary>
        public IReadOnlyList<CheckoutTagViewModel> Tags { get; init; } = [];

        public int TotalOwnedQuantity { get; init; }

        public static CheckedOutCardViewModel From(
            CardPrinting printing,
            DateTime checkedOutDate,
            int checkedOutQuantity,
            int totalOwnedQuantity,
            IReadOnlyList<CheckoutTagViewModel> tags) => new()
        {
            CardID = printing.CardID,
            CardName = printing.CardName,
            CardType = printing.CardType,
            CheckedOutDate = checkedOutDate,
            CheckedOutQuantity = checkedOutQuantity,
            ImageURLSmall = printing.ImageURLSmall,
            Price = printing.Price,
            PrintingID = printing.PrintingID,
            PrintVariant = printing.PrintVariant,
            RarityCode = printing.RarityCode,
            RarityName = printing.RarityName,
            SetCode = printing.SetCode,
            SetName = printing.SetName,
            Tags = tags,
            TotalOwnedQuantity = totalOwnedQuantity
        };
    }
}
