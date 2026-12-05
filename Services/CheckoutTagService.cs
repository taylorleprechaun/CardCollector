using CardCollector.Data.Models;
using CardCollector.Models;
using CardCollector.Repository;
using CardCollector.Rules;

namespace CardCollector.Services
{
    public sealed class CheckoutTagService : ICheckoutTagService
    {
        private const string NOT_CHECKED_OUT_MESSAGE = "That card is no longer checked out.";

        private readonly ICheckedOutRepository _checkedOutRepository;
        private readonly ICheckoutTagRepository _checkoutTagRepository;

        public CheckoutTagService(ICheckedOutRepository checkedOutRepository, ICheckoutTagRepository checkoutTagRepository)
        {
            _checkedOutRepository = checkedOutRepository;
            _checkoutTagRepository = checkoutTagRepository;
        }

        public async Task<SaveResult> AddAsync(string? name)
        {
            var (result, _) = await AddTagAsync(name).ConfigureAwait(false);
            return result;
        }

        public async Task<(SaveResult Result, CheckoutTag? Tag)> AddTagToCheckoutAsync(int printingID, string? tagName)
        {
            if (await _checkedOutRepository.GetAsync(printingID).ConfigureAwait(false) is null)
                return (SaveResult.Missing(NOT_CHECKED_OUT_MESSAGE), null);

            var (result, tag) = await FindOrCreateTagAsync(tagName).ConfigureAwait(false);
            if (!result.Succeeded || tag is null)
                return (result, null);

            await _checkedOutRepository.AddTagAsync(printingID, tag.ID).ConfigureAwait(false);
            return (SaveResult.Success(), tag);
        }

        public async Task<bool> DeleteAsync(int id) =>
            await _checkoutTagRepository.DeleteAsync(id).ConfigureAwait(false);

        public async Task<IReadOnlyList<CheckoutTagSummary>> GetAllAsync() =>
            await _checkoutTagRepository.GetAllAsync().ConfigureAwait(false);

        public async Task<bool> RemoveTagFromCheckoutAsync(int printingID, int tagID) =>
            await _checkedOutRepository.RemoveTagAsync(printingID, tagID).ConfigureAwait(false);

        public async Task<SaveResult> RenameAsync(int id, string? name)
        {
            var normalized = CheckoutTagRules.NormalizeName(name);
            var errors = CheckoutTagRules.ValidateName(normalized);
            if (errors.Count > 0)
                return SaveResult.Failure(errors);

            var existing = await _checkoutTagRepository.GetByNameAsync(normalized).ConfigureAwait(false);
            if (existing is not null && existing.ID != id)
                return SaveResult.Failure([DuplicateMessage(existing.Name)]);

            var renamed = await _checkoutTagRepository.RenameAsync(id, normalized).ConfigureAwait(false);
            return renamed ? SaveResult.Success() : SaveResult.Missing("That tag no longer exists.");
        }

        public async Task<SaveResult> SetTagsAsync(int printingID, IReadOnlyCollection<int> tagIDs, string? newTagName)
        {
            if (tagIDs is null) throw new ArgumentNullException(nameof(tagIDs));

            if (await _checkedOutRepository.GetAsync(printingID).ConfigureAwait(false) is null)
                return SaveResult.Missing(NOT_CHECKED_OUT_MESSAGE);

            var wanted = tagIDs.ToHashSet();
            if (!string.IsNullOrWhiteSpace(newTagName))
            {
                var (result, tag) = await FindOrCreateTagAsync(newTagName).ConfigureAwait(false);
                if (!result.Succeeded || tag is null)
                    return result;

                wanted.Add(tag.ID);
            }

            await _checkedOutRepository.SetTagsAsync(printingID, wanted).ConfigureAwait(false);
            return SaveResult.Success();
        }

        private static string DuplicateMessage(string name) => $"A tag named \"{name}\" already exists.";

        private async Task<(SaveResult Result, CheckoutTag? Tag)> AddTagAsync(string? name)
        {
            var normalized = CheckoutTagRules.NormalizeName(name);
            var errors = CheckoutTagRules.ValidateName(normalized);
            if (errors.Count > 0)
                return (SaveResult.Failure(errors), null);

            var existing = await _checkoutTagRepository.GetByNameAsync(normalized).ConfigureAwait(false);
            if (existing is not null)
                return (SaveResult.Failure([DuplicateMessage(existing.Name)]), null);

            var now = DateTime.UtcNow;
            var tag = new CheckoutTag { DateCreated = now, DateModified = now, Name = normalized };
            await _checkoutTagRepository.AddAsync(tag).ConfigureAwait(false);
            return (SaveResult.Success(), tag);
        }

        /// <summary>Returns the tag with this name (ignoring case), creating it when there is none.</summary>
        private async Task<(SaveResult Result, CheckoutTag? Tag)> FindOrCreateTagAsync(string? name)
        {
            var existing = await _checkoutTagRepository.GetByNameAsync(CheckoutTagRules.NormalizeName(name)).ConfigureAwait(false);
            return existing is not null
                ? (SaveResult.Success(), existing)
                : await AddTagAsync(name).ConfigureAwait(false);
        }
    }
}
