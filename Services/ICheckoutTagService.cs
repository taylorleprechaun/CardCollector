using CardCollector.Data.Models;
using CardCollector.Models;

namespace CardCollector.Services
{
    /// <summary>
    /// Manages the tags that group checked-out cards and which tags each checkout carries.
    /// </summary>
    public interface ICheckoutTagService
    {
        /// <summary>
        /// Validates and adds a new tag. Validation failures (blank, too long, duplicate name) are returned in the result.
        /// </summary>
        Task<SaveResult> AddAsync(string? name);

        /// <summary>
        /// Adds the tag named <paramref name="tagName"/> to the checked-out printing, reusing an existing tag with that
        /// name (ignoring case) or creating it. Returns the tag on success; an invalid name changes nothing, and a
        /// printing that isn't checked out is reported as not found.
        /// </summary>
        Task<(SaveResult Result, CheckoutTag? Tag)> AddTagToCheckoutAsync(int printingID, string? tagName);

        /// <summary>
        /// Deletes the tag and removes it from every checkout. Returns false if it doesn't exist.
        /// </summary>
        Task<bool> DeleteAsync(int id);

        /// <summary>
        /// Returns every tag, alphabetically, with how many checkouts carry it.
        /// </summary>
        Task<IReadOnlyList<CheckoutTagSummary>> GetAllAsync();

        /// <summary>
        /// Removes the tag from the checked-out printing. Returns false if it didn't have it.
        /// </summary>
        Task<bool> RemoveTagFromCheckoutAsync(int printingID, int tagID);

        /// <summary>
        /// Validates and renames a tag. Validation failures are returned in the result; a missing tag is reported as not found.
        /// </summary>
        Task<SaveResult> RenameAsync(int id, string? name);

        /// <summary>
        /// Replaces the checked-out printing's tags with <paramref name="tagIDs"/>, plus the tag named
        /// <paramref name="newTagName"/> when one is given (an existing tag with that name is reused, otherwise it's created).
        /// An invalid new name changes nothing; a printing that isn't checked out is reported as not found.
        /// </summary>
        Task<SaveResult> SetTagsAsync(int printingID, IReadOnlyCollection<int> tagIDs, string? newTagName);
    }
}
