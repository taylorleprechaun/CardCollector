using CardCollector.Data;
using CardCollector.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace CardCollector.Repository
{
    public sealed class CheckedOutRepository : ICheckedOutRepository
    {
        private readonly AppDBContext _context;

        public CheckedOutRepository(AppDBContext context)
        {
            _context = context;
        }

        public async Task AddAsync(CheckedOutCard entry)
        {
            if (entry is null) throw new ArgumentNullException(nameof(entry));

            _context.CheckedOutCards.Add(entry);
            await _context.SaveChangesAsync().ConfigureAwait(false);
        }

        public async Task<bool> AddTagAsync(int printingID, int tagID)
        {
            var entry = await GetAsync(printingID).ConfigureAwait(false);
            if (entry is null || !await _context.CheckoutTags.AnyAsync(t => t.ID == tagID).ConfigureAwait(false))
                return false;

            var hasTag = await _context.CheckedOutCardTags
                .AnyAsync(l => l.CheckedOutCardID == entry.ID && l.CheckoutTagID == tagID)
                .ConfigureAwait(false);
            if (!hasTag)
            {
                _context.CheckedOutCardTags.Add(new CheckedOutCardTag { CheckedOutCardID = entry.ID, CheckoutTagID = tagID, DateCreated = DateTime.UtcNow });
                await _context.SaveChangesAsync().ConfigureAwait(false);
            }

            return true;
        }

        public async Task<IReadOnlyList<CheckedOutCard>> GetAllAsync() =>
            await _context.CheckedOutCards
                .Include(c => c.Tags)
                    .ThenInclude(t => t.CheckoutTag)
                .OrderByDescending(c => c.CheckedOutDate)
                .ToListAsync()
                .ConfigureAwait(false);

        public async Task<CheckedOutCard?> GetAsync(int printingID) =>
            await _context.CheckedOutCards
                .FirstOrDefaultAsync(c => c.CatalogPrintingID == printingID)
                .ConfigureAwait(false);

        public async Task<IReadOnlyDictionary<int, (DateTime Date, int Quantity)>> GetCheckedOutLookupAsync()
        {
            var records = await _context.CheckedOutCards
                .Select(c => new { PrintingID = c.CatalogPrintingID, c.CheckedOutDate, c.Quantity })
                .ToListAsync()
                .ConfigureAwait(false);

            return records.ToDictionary(r => r.PrintingID, r => (r.CheckedOutDate, r.Quantity));
        }

        public async Task<bool> RemoveAsync(int printingID)
        {
            // Loading the tag links lets EF remove them with the checkout, so Check In prunes them even
            // where the provider doesn't enforce the cascade.
            var entry = await _context.CheckedOutCards
                .Include(c => c.Tags)
                .FirstOrDefaultAsync(c => c.CatalogPrintingID == printingID)
                .ConfigureAwait(false);
            if (entry is null)
                return false;

            _context.CheckedOutCards.Remove(entry);
            await _context.SaveChangesAsync().ConfigureAwait(false);
            return true;
        }

        public async Task<bool> RemoveTagAsync(int printingID, int tagID)
        {
            var link = await _context.CheckedOutCardTags
                .FirstOrDefaultAsync(l => l.CheckedOutCard!.CatalogPrintingID == printingID && l.CheckoutTagID == tagID)
                .ConfigureAwait(false);
            if (link is null)
                return false;

            _context.CheckedOutCardTags.Remove(link);
            await _context.SaveChangesAsync().ConfigureAwait(false);
            return true;
        }

        public async Task<bool> SetTagsAsync(int printingID, IReadOnlyCollection<int> tagIDs)
        {
            if (tagIDs is null) throw new ArgumentNullException(nameof(tagIDs));

            var entry = await _context.CheckedOutCards
                .Include(c => c.Tags)
                .FirstOrDefaultAsync(c => c.CatalogPrintingID == printingID)
                .ConfigureAwait(false);
            if (entry is null)
                return false;

            var requested = tagIDs.ToHashSet();
            var existingTagIDs = await _context.CheckoutTags
                .Where(t => requested.Contains(t.ID))
                .Select(t => t.ID)
                .ToListAsync()
                .ConfigureAwait(false);
            var wanted = existingTagIDs.ToHashSet();

            foreach (var link in entry.Tags.Where(l => !wanted.Contains(l.CheckoutTagID)).ToList())
                entry.Tags.Remove(link);

            var now = DateTime.UtcNow;
            var kept = entry.Tags.Select(l => l.CheckoutTagID).ToHashSet();
            foreach (var tagID in wanted.Where(id => !kept.Contains(id)))
                entry.Tags.Add(new CheckedOutCardTag { CheckoutTagID = tagID, DateCreated = now });

            await _context.SaveChangesAsync().ConfigureAwait(false);
            return true;
        }

        public async Task UpdateAsync(int printingID, int quantity)
        {
            var entry = await GetAsync(printingID).ConfigureAwait(false);
            if (entry is null)
                return;

            entry.Quantity = quantity;
            entry.DateModified = DateTime.UtcNow;
            await _context.SaveChangesAsync().ConfigureAwait(false);
        }
    }
}
