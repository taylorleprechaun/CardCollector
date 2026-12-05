using CardCollector.Data;
using CardCollector.Data.Models;
using CardCollector.Models;
using Microsoft.EntityFrameworkCore;

namespace CardCollector.Repository
{
    public sealed class CheckoutTagRepository : ICheckoutTagRepository
    {
        private readonly AppDBContext _context;

        public CheckoutTagRepository(AppDBContext context)
        {
            _context = context;
        }

        public async Task AddAsync(CheckoutTag tag)
        {
            if (tag is null) throw new ArgumentNullException(nameof(tag));

            _context.CheckoutTags.Add(tag);
            await _context.SaveChangesAsync().ConfigureAwait(false);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var tag = await _context.CheckoutTags
                .Include(t => t.CheckedOutCards)
                .FirstOrDefaultAsync(t => t.ID == id)
                .ConfigureAwait(false);
            if (tag is null)
                return false;

            // Loading the links lets EF remove them itself too, so the prune doesn't depend on the provider enforcing the cascade.
            _context.CheckoutTags.Remove(tag);
            await _context.SaveChangesAsync().ConfigureAwait(false);
            return true;
        }

        public async Task<IReadOnlyList<CheckoutTagSummary>> GetAllAsync()
        {
            var tags = await _context.CheckoutTags
                .Select(t => new CheckoutTagSummary(t.ID, t.Name, t.CheckedOutCards.Count))
                .ToListAsync()
                .ConfigureAwait(false);

            return tags.OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public async Task<CheckoutTag?> GetByNameAsync(string name)
        {
            if (name is null) throw new ArgumentNullException(nameof(name));

            var lowered = name.ToLower();
            return await _context.CheckoutTags
                .FirstOrDefaultAsync(t => t.Name.ToLower() == lowered)
                .ConfigureAwait(false);
        }

        public async Task<bool> RenameAsync(int id, string name)
        {
            if (name is null) throw new ArgumentNullException(nameof(name));

            var tag = await _context.CheckoutTags.FirstOrDefaultAsync(t => t.ID == id).ConfigureAwait(false);
            if (tag is null)
                return false;

            tag.Name = name;
            tag.DateModified = DateTime.UtcNow;
            await _context.SaveChangesAsync().ConfigureAwait(false);
            return true;
        }
    }
}
