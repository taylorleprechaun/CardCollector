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
        /// Deletes the tag and removes it from every checkout. Returns false if it doesn't exist.
        /// </summary>
        Task<bool> DeleteAsync(int id);

        /// <summary>
        /// Returns every tag, alphabetically, with how many checkouts carry it.
        /// </summary>
        Task<IReadOnlyList<CheckoutTagSummary>> GetAllAsync();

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
