using CardCollector.Data.Models;
using CardCollector.Models;

namespace CardCollector.Repository
{
    /// <summary>
    /// Provides data access for the tags that group checked-out cards.
    /// </summary>
    public interface ICheckoutTagRepository
    {
        /// <summary>
        /// Persists a new tag.
        /// </summary>
        Task AddAsync(CheckoutTag tag);

        /// <summary>
        /// Deletes the tag and removes it from every checkout. Returns false if it doesn't exist.
        /// </summary>
        Task<bool> DeleteAsync(int id);

        /// <summary>
        /// Returns every tag, alphabetically, with how many checkouts carry it.
        /// </summary>
        Task<IReadOnlyList<CheckoutTagSummary>> GetAllAsync();

        /// <summary>
        /// Returns the tag with this name, ignoring case, or null if there is none.
        /// </summary>
        Task<CheckoutTag?> GetByNameAsync(string name);

        /// <summary>
        /// Renames the tag. Returns false if it doesn't exist.
        /// </summary>
        Task<bool> RenameAsync(int id, string name);
    }
}
