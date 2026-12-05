using CardCollector.Data.Models;

namespace CardCollector.Repository
{
    /// <summary>
    /// Provides data access for checked-out card records, one per catalog printing.
    /// </summary>
    public interface ICheckedOutRepository
    {
        /// <summary>
        /// Persists a new checked-out card record.
        /// </summary>
        Task AddAsync(CheckedOutCard entry);

        /// <summary>
        /// Adds the tag to the catalog printing's checkout; adding a tag it already has changes nothing. Returns false
        /// if the printing isn't checked out or the tag doesn't exist.
        /// </summary>
        Task<bool> AddTagAsync(int printingID, int tagID);

        /// <summary>
        /// Returns all checked-out card records, with their tags, ordered by checkout date descending.
        /// </summary>
        Task<IReadOnlyList<CheckedOutCard>> GetAllAsync();

        /// <summary>
        /// Returns the checked-out record for the catalog printing, or null if it isn't checked out.
        /// </summary>
        Task<CheckedOutCard?> GetAsync(int printingID);

        /// <summary>
        /// Returns each checked-out catalog printing's checkout date and quantity, keyed by printing ID.
        /// </summary>
        Task<IReadOnlyDictionary<int, (DateTime Date, int Quantity)>> GetCheckedOutLookupAsync();

        /// <summary>
        /// Deletes the checked-out record for the catalog printing, and its tags. Returns false if it wasn't checked out.
        /// </summary>
        Task<bool> RemoveAsync(int printingID);

        /// <summary>
        /// Removes the tag from the catalog printing's checkout. Returns false if the checkout didn't have it.
        /// </summary>
        Task<bool> RemoveTagAsync(int printingID, int tagID);

        /// <summary>
        /// Replaces the catalog printing's checkout tags with <paramref name="tagIDs"/>; IDs of tags that don't exist
        /// are ignored and an empty set leaves it untagged. Returns false if the printing isn't checked out.
        /// </summary>
        Task<bool> SetTagsAsync(int printingID, IReadOnlyCollection<int> tagIDs);

        /// <summary>
        /// Updates the quantity on the catalog printing's checked-out record, if there is one.
        /// </summary>
        Task UpdateAsync(int printingID, int quantity);
    }
}
