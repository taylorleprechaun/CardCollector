using CardCollector.Data.Models;
using CardCollector.DTO;
using CardCollector.Models.Catalog;
using CardCollector.ViewModels;

namespace CardCollector.Services
{
    /// <summary>
    /// Coordinates card data from the JSON source with the user's collection state in SQLite.
    /// </summary>
    public interface ICardService
    {
        /// <summary>
        /// Adds a new entry for the catalog printing to the collection.
        /// </summary>
        /// <exception cref="ArgumentException">The printing is not an active catalog printing.</exception>
        Task AddEntryAsync(
            int printingID, CollectionStatus status,
            int quantity, CardCondition? condition, CardEdition? edition,
            AcquisitionMethod? acquisitionMethod,
            DateTime? purchaseDate, decimal? purchasePrice, decimal? marketPriceAtEntry = null);

        /// <summary>
        /// Stages the catalog printing into the cart as a pending order line, defaulting Condition to Near Mint, Edition to
        /// 1st Edition, and Purchase Date to today — the rest is filled in later from the Cart page. Returns the cart's new
        /// total line count and cost, plus the new staged quantity for this printing.
        /// </summary>
        /// <exception cref="ArgumentException">The printing is not an active catalog printing.</exception>
        Task<(int Count, decimal Total, int CartQuantity)> AddToCartAsync(int printingID, int quantity, decimal? marketPrice);

        /// <summary>
        /// Fetches live prices for all owned entries, persists a daily snapshot, and returns the total value with a per-set breakdown.
        /// Calls <paramref name="onProgress"/> with (current, total) after each price is fetched when doing a live calculation.
        /// </summary>
        Task<(decimal TotalValue, int CardCount, IReadOnlyList<(string Label, decimal Value)> SetValueBreakdown, IReadOnlyList<(string CardName, string SetName, string RarityName, decimal Value)> TopValueCards)> CalculateCurrentMarketValueAsync(Func<int, int, Task>? onProgress = null);

        /// <summary>
        /// Computes and persists today's wishlist cost-to-complete snapshot (sum of live printing price *
        /// QuantityNeeded across every wishlist item), or returns today's already-persisted snapshot if one exists.
        /// </summary>
        Task<(decimal TotalValue, int CountRemaining)> CalculateWishlistRemainingValueAsync();

        /// <summary>
        /// Checks whether TCGPlayer lists the catalog printing in the given edition. Returns null if it does,
        /// <see cref="EditionAuditCategory.EditionMismatch"/> if it lists other editions only, and
        /// <see cref="EditionAuditCategory.Unverifiable"/> if the printing has no linked TCGPlayer product.
        /// </summary>
        Task<EditionAuditCategory?> CheckEntryEditionAsync(int printingID, CardEdition edition);

        /// <summary>
        /// Clears the checked-out status of the catalog printing.
        /// </summary>
        Task CheckInCardAsync(int printingID);

        /// <summary>
        /// Sets the checked-out quantity of the catalog printing. Creates a new record if none exists (recording today as
        /// the checkout date); updates the quantity on an existing record.
        /// </summary>
        /// <exception cref="ArgumentException">The printing is not an active catalog printing.</exception>
        Task CheckOutCardAsync(int printingID, int quantity);

        /// <summary>
        /// Records the catalog printings as dismissed so they no longer appear as upgrade opportunities.
        /// </summary>
        /// <exception cref="ArgumentException">A printing is not an active catalog printing; nothing is dismissed.</exception>
        Task DismissNewPrintingsAsync(IReadOnlyCollection<int> printingIDs);

        /// <summary>
        /// Returns the card with the given ID from the in-memory card data, or null if not found.
        /// </summary>
        Card? GetCardByID(int cardID);

        /// <summary>
        /// Returns an active catalog printing with its card, or null when the ID names none.
        /// </summary>
        CatalogPrintingRef? GetPrintingByID(int printingID);

        /// <summary>
        /// Returns up to maxResults card name suggestions whose names contain the given query string.
        /// </summary>
        IEnumerable<string> GetCardNameSuggestions(string query, int maxResults = 10);

        /// <summary>
        /// Returns the price history for the given catalog card, with one series per collection entry.
        /// </summary>
        Task<IReadOnlyList<CardPriceHistorySeries>> GetCardPriceHistoryAsync(int cardID);

        /// <summary>
        /// Returns the total line count and total cost across every staged (not-yet-submitted) cart line.
        /// </summary>
        Task<(int Count, decimal Total)> GetCartSummaryAsync();

        /// <summary>
        /// Returns aggregated collection statistics including rarity, set, acquisition, and value breakdowns.
        /// </summary>
        Task<CollectionStatsViewModel> GetCollectionStatsAsync();

        /// <summary>
        /// Returns high-level stats for the dashboard: counts, market value, and wishlist size.
        /// </summary>
        Task<DashboardStats> GetDashboardStatsAsync();

        /// <summary>
        /// Returns all owned entries enriched with card and set data.
        /// </summary>
        Task<IEnumerable<OrderEntryViewModel>> GetEnrichedOwnedAsync();

        /// <summary>
        /// Returns all collection entries for the given card ID across all artworks.
        /// </summary>
        Task<IEnumerable<CollectionEntry>> GetEntriesByCardIDAsync(int cardID);

        /// <summary>
        /// Returns owned entries grouped by printing, annotated with preferred-version and completion status.
        /// </summary>
        Task<IEnumerable<CollectionGroupViewModel>> GetGroupedOwnedAsync();

        /// <summary>
        /// Returns all cards with a preferred version where a newer set printing exists and has not been dismissed.
        /// </summary>
        Task<IReadOnlyList<NewPrintingOpportunityViewModel>> GetNewPrintingOpportunitiesAsync();

        /// <summary>
        /// Returns up to <paramref name="maxResults"/> distinct names of cards with a pending order that contain
        /// <paramref name="query"/>, sorted; empty for a blank query.
        /// </summary>
        Task<IReadOnlyList<string>> GetOrderedCardNameSuggestionsAsync(string query, int maxResults = 10);

        /// <summary>
        /// Returns the distinct set names (falling back to the set code when the name is unknown) and rarity names of
        /// the owned collection's printings, sorted, for the Set and Rarity filter lists.
        /// </summary>
        Task<(IReadOnlyList<string> SetNames, IReadOnlyList<string> RarityNames)> GetOwnedFilterOptionsAsync();

        /// <summary>
        /// Returns the distinct set codes and rarity names of the owned collection's printings, sorted, for filter lists.
        /// </summary>
        Task<(IReadOnlyList<string> SetCodes, IReadOnlyList<string> RarityNames)> GetOwnedSetCodesAndRarityNamesAsync();

        /// <summary>
        /// Returns every staged (not-yet-submitted) cart line, enriched with card and set data.
        /// </summary>
        Task<IReadOnlyList<PendingOrderLineViewModel>> GetPendingCartAsync();

        /// <summary>
        /// Returns every active catalog card that has value history, under its current name and sorted by it, for the Stats
        /// page's price-history picker.
        /// </summary>
        Task<IReadOnlyList<PriceHistoryCardViewModel>> GetPriceHistoryCardsAsync();

        /// <summary>
        /// Builds a purchase plan by walking the purchase-priority list in order and taking candidates that fit
        /// within <paramref name="totalBudget"/> and/or <paramref name="maxCards"/>, skipping (not stopping at)
        /// any candidate too expensive to fit so a cheaper, lower-priority one further down can still be taken.
        /// Each candidate's cost accounts for the quantity still needed to complete that printing.
        /// </summary>
        Task<PurchasePlanViewModel> GetPurchasePlanAsync(decimal? totalBudget = null, int? maxCards = null, decimal? maxPricePerCard = null, DateTime? asOfUTC = null);

        /// <summary>
        /// Single-item counterpart to <see cref="GetPurchasePriorityCandidatesAsync"/> — no budget-fill, no
        /// wishlist-wide iteration. Returns null if the printing is unknown, already covered, or over
        /// <paramref name="maxPrice"/>.
        /// </summary>
        Task<PurchasePriorityCandidateViewModel?> GetPurchasePriorityCandidateAsync(int printingID, decimal? maxPrice = null, DateTime? asOfUTC = null);

        /// <summary>
        /// Returns every not-yet-complete preferred printing on the wishlist, ordered so the ones worth
        /// prioritizing come first — printings that are themselves one of only 1-2 foil prints a card has ever
        /// had, gone 5+ years without a reprint, on a card old enough to judge. Everything else still appears
        /// afterward so it can still fill out a budget. Excludes cards where any preferred artwork is already
        /// fully collected. When <paramref name="maxPrice"/> is given, only printings currently priced at or
        /// below it are returned.
        /// </summary>
        Task<IReadOnlyList<PurchasePriorityCandidateViewModel>> GetPurchasePriorityCandidatesAsync(DateTime? asOfUTC = null, decimal? maxPrice = null);

        /// <summary>
        /// Returns a random card that has no preferred version set for any of its artworks.
        /// </summary>
        Task<Card?> GetRandomUncollectedAsync();

        /// <summary>
        /// Returns every tracked printing for the given card ID. A card can have any number of tracked
        /// printings at once, each independently targeted.
        /// </summary>
        Task<IReadOnlyList<PreferredVersion>> GetTrackedPrintingsByCardIDAsync(int cardID);

        /// <summary>
        /// Returns all preferred versions that have not yet been ordered or owned.
        /// </summary>
        Task<IEnumerable<WishlistItemViewModel>> GetWishlistAsync();

        /// <summary>
        /// Returns the distinct rarity names present in the current wishlist.
        /// </summary>
        Task<IReadOnlyList<string>> GetWishlistDistinctRarityNamesAsync();

        /// <summary>
        /// Returns the distinct set names present in the current wishlist.
        /// </summary>
        Task<IReadOnlyList<string>> GetWishlistDistinctSetNamesAsync();

        /// <summary>
        /// Returns the wishlist row for one tracked printing, or null if there is no such tracked printing or the
        /// collection already holds its target quantity. Looks up only that printing, unlike <see cref="GetWishlistAsync"/>.
        /// </summary>
        Task<WishlistItemViewModel?> GetWishlistItemAsync(int preferredVersionID);

        /// <summary>
        /// Marks the given card as ignored, excluding it from Dashboard progress tracking. No-ops if already ignored.
        /// </summary>
        Task IgnoreCardAsync(int cardID);

        /// <summary>
        /// Returns true if the given card is currently ignored from Dashboard progress tracking.
        /// </summary>
        Task<bool> IsCardIgnoredAsync(int cardID);

        /// <summary>
        /// Deletes the tracked printing with the given ID, removing it from the wishlist.
        /// </summary>
        Task RemoveFromWishlistAsync(int preferredVersionID);

        /// <summary>
        /// Tracks the catalog printing, inserting a new tracked printing if it isn't already tracked, or updating it in
        /// place if it is. A card can have any number of tracked printings at once. When
        /// <paramref name="desiredQuantity"/> is null, a newly-created tracked printing defaults to wanting 3 copies and
        /// an existing one keeps its current target.
        /// </summary>
        /// <exception cref="ArgumentException">The printing is not an active catalog printing.</exception>
        Task SavePreferredVersionAsync(int printingID, int? desiredQuantity = null);

        /// <summary>
        /// Returns a paginated, filtered page of browseable cards matching the given criteria.
        /// </summary>
        Task<PagedResult<CardListItemViewModel>> SearchCardsAsync(BrowseSearchCriteria criteria);

        /// <summary>
        /// Returns a paginated, filtered page of checked-out cards matching the given criteria.
        /// </summary>
        Task<PagedResult<CheckedOutCardViewModel>> SearchCheckedOutAsync(CheckedOutSearchCriteria criteria);

        /// <summary>
        /// Cross-checks collection entries' recorded Edition against the live pricing data for that printing,
        /// returning a paginated, filtered page of the ones that look like data-entry mistakes.
        /// </summary>
        Task<PagedResult<EditionAuditGroupViewModel>> SearchEditionAuditAsync(EditionAuditSearchCriteria criteria);

        /// <summary>
        /// Returns a paginated, filtered page of owned collection groups matching the given criteria.
        /// </summary>
        Task<PagedResult<CollectionGroupViewModel>> SearchGroupedOwnedAsync(CollectionSearchCriteria criteria);

        /// <summary>
        /// Returns a filtered page of pending orders sorted by card name, then set code, then newest first, each annotated
        /// with an edition-audit category when its recorded Edition doesn't match (or can't be verified against) the live
        /// pricing data for its printing. The result also carries the card count and total cost across every match, and
        /// the set and rarity names across every order for the filters.
        /// </summary>
        Task<OrderSearchResult> SearchOrdersAsync(OrderSearchCriteria criteria);

        /// <summary>
        /// Returns a paginated, filtered, and sorted page of wishlist items.
        /// </summary>
        Task<WishlistSearchResult> SearchWishlistAsync(WishlistSearchCriteria criteria);

        /// <summary>
        /// Sets how many copies of the given tracked printing the user wants to own, clamped to [1, 99].
        /// Returns false if no tracked printing exists with the given ID.
        /// </summary>
        Task<bool> SetDesiredQuantityAsync(int preferredVersionID, int desiredQuantity);

        /// <summary>
        /// Converts every reviewed staged cart line into a real Ordered collection entry, then removes
        /// just those lines from the cart. Lines not covered by <paramref name="overrides"/> are left staged.
        /// Returns the number of entries created, their total cost, and any edition-mismatch warnings
        /// raised while committing.
        /// </summary>
        Task<(int Count, decimal Total, IReadOnlyList<string> EditionWarnings)> SubmitCartAsync(IReadOnlyList<CartLineOverride> overrides);

        /// <summary>
        /// Clears the ignored status for the given card, resuming Dashboard progress tracking for it. No-ops if not currently ignored.
        /// </summary>
        Task UnignoreCardAsync(int cardID);

        /// <summary>
        /// Saves a cart line's condition, edition, market price, purchase date, purchase price, and quantity
        /// (clamped to the valid cart quantity range). Returns false if no such line exists.
        /// </summary>
        Task<bool> UpdateCartLineAsync(CartLineOverride line);

        /// <summary>
        /// Moves the tracked printing with the given ID to a newer catalog printing of the same card, preserving its
        /// desired quantity.
        /// </summary>
        /// <exception cref="ArgumentException">The new printing is not an active catalog printing.</exception>
        Task UpgradePreferredVersionAsync(int preferredVersionID, int newPrintingID);
    }
}
