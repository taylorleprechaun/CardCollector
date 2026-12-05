using System.Globalization;
using System.Text.Json;
using CardCollector.Extensions;
using CardCollector.Models;
using CardCollector.Services;
using CardCollector.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CardCollector.Pages
{
    public sealed class CheckedOutModel : SearchablePageModel
    {
        /// <summary>Response header carrying the tag an inline add applied, as URL-encoded JSON, so the page can offer it everywhere.</summary>
        public const string ADDED_TAG_HEADER = "X-Checkout-Tag";

        /// <summary>The Tag filter value that matches checkouts with no tags.</summary>
        public const string UNTAGGED_FILTER = "untagged";

        private readonly ICardService _cardService;
        private readonly ICheckoutTagService _checkoutTagService;
        private readonly IRazorPartialRenderer _razorPartialRenderer;

        public override int ActiveFilterCount => base.ActiveFilterCount + (string.IsNullOrEmpty(Tag) ? 0 : 1);

        public IReadOnlyList<string> AvailableRarityNames { get; private set; } = [];

        public IReadOnlyList<string> AvailableSetNames { get; private set; } = [];

        public IReadOnlyList<CheckoutTagSummary> AvailableTags { get; private set; } = [];

        public override bool HasActiveFilters => base.HasActiveFilters || !string.IsNullOrEmpty(Tag);

        public PagedResult<CheckedOutCardViewModel> Results { get; private set; } = new();

        /// <summary>The Tag filter: empty for any, <see cref="UNTAGGED_FILTER"/>, or a tag ID.</summary>
        [BindProperty(SupportsGet = true)]
        public string? Tag { get; set; }

        protected override ICardService CardService => _cardService;

        public CheckedOutModel(ICardService cardService, ICheckoutTagService checkoutTagService, IRazorPartialRenderer razorPartialRenderer)
        {
            _cardService = cardService;
            _checkoutTagService = checkoutTagService;
            _razorPartialRenderer = razorPartialRenderer;
        }

        public string GetFilterParams()
        {
            NormalizeTag();
            return $"cardType={Uri.EscapeDataString(CardType ?? string.Empty)}&setName={Uri.EscapeDataString(SetName ?? string.Empty)}&rarityName={Uri.EscapeDataString(RarityName ?? string.Empty)}&tag={Uri.EscapeDataString(Tag ?? string.Empty)}&pageNumber={PageNumber}&pageSize={PageSize}&query={Uri.EscapeDataString(Query ?? string.Empty)}";
        }

        public override IReadOnlyDictionary<string, string?> GetPaginationParams()
        {
            NormalizeTag();
            return new Dictionary<string, string?>(base.GetPaginationParams())
            {
                ["tag"] = Tag
            };
        }

        public async Task OnGetAsync()
        {
            NormalizeSearchParameters();
            NormalizeTag();

            (AvailableSetNames, AvailableRarityNames) = await _cardService.GetOwnedFilterOptionsAsync().ConfigureAwait(false);
            AvailableTags = await _checkoutTagService.GetAllAsync().ConfigureAwait(false);
            Results = await _cardService.SearchCheckedOutAsync(BuildCriteria(PageNumber, PageSize)).ConfigureAwait(false);
        }

        public async Task<IActionResult> OnGetManageTagsAsync()
        {
            var tags = await _checkoutTagService.GetAllAsync().ConfigureAwait(false);
            var html = await _razorPartialRenderer.RenderPartialAsync(this, "_ManageTagsList", new ManageTagsViewModel
            {
                FilterParams = GetFilterParams(),
                Tags = tags
            }).ConfigureAwait(false);
            return Content(html, "text/html");
        }

        public async Task<IActionResult> OnGetTagChoicesAsync()
        {
            var tags = await _checkoutTagService.GetAllAsync().ConfigureAwait(false);
            var html = await _razorPartialRenderer.RenderPartialAsync(this, "_TagChoices", tags).ConfigureAwait(false);
            return Content(html, "text/html");
        }

        public async Task<IActionResult> OnPostAddCardTagAsync(int printingID, string? tagName)
        {
            var (result, tag) = await _checkoutTagService.AddTagToCheckoutAsync(printingID, tagName).ConfigureAwait(false);
            if (!result.Succeeded && !result.NotFound)
                return RespondWithError(result);

            if (tag is not null)
                Response.Headers[ADDED_TAG_HEADER] = Uri.EscapeDataString(JsonSerializer.Serialize(new { id = tag.ID, name = tag.Name }));

            return await RespondAfterMutationAsync(printingID).ConfigureAwait(false);
        }

        public async Task<IActionResult> OnPostAddTagAsync(string? name)
        {
            var result = await _checkoutTagService.AddAsync(name).ConfigureAwait(false);
            SetResultMessage(result, "Tag added.");
            return RedirectToPage(BuildFilterRedirect());
        }

        public async Task<IActionResult> OnPostCheckInAsync(int printingID)
        {
            await _cardService.CheckInCardAsync(printingID).ConfigureAwait(false);
            return await RespondAfterMutationAsync(printingID).ConfigureAwait(false);
        }

        public async Task<IActionResult> OnPostCheckOutAsync(int printingID, int quantity)
        {
            if (quantity >= 1)
                await _cardService.CheckOutCardAsync(printingID, quantity).ConfigureAwait(false);
            return await RespondAfterMutationAsync(printingID).ConfigureAwait(false);
        }

        public async Task<IActionResult> OnPostDeleteTagAsync(int id)
        {
            var deleted = await _checkoutTagService.DeleteAsync(id).ConfigureAwait(false);
            if (deleted)
                TempData["Success"] = "Tag deleted.";
            else
                TempData["Error"] = "That tag no longer exists.";

            // A filter on the deleted tag would match nothing, so drop it.
            NormalizeTag();
            if (Tag == id.ToString(CultureInfo.InvariantCulture))
                Tag = null;

            return RedirectToPage(BuildFilterRedirect());
        }

        public async Task<IActionResult> OnPostRemoveCardTagAsync(int printingID, int tagID)
        {
            await _checkoutTagService.RemoveTagFromCheckoutAsync(printingID, tagID).ConfigureAwait(false);
            return await RespondAfterMutationAsync(printingID).ConfigureAwait(false);
        }

        public async Task<IActionResult> OnPostRenameTagAsync(int id, string? name)
        {
            var result = await _checkoutTagService.RenameAsync(id, name).ConfigureAwait(false);
            SetResultMessage(result, "Tag renamed.");
            return RedirectToPage(BuildFilterRedirect());
        }

        public async Task<IActionResult> OnPostSetTagsAsync(int printingID, int[]? tagIDs, string? newTagName)
        {
            var result = await _checkoutTagService.SetTagsAsync(printingID, tagIDs ?? [], newTagName).ConfigureAwait(false);
            if (!result.Succeeded && !result.NotFound)
                return RespondWithError(result);

            // A printing that is no longer checked out falls through: its row comes back empty and drops out.
            return await RespondAfterMutationAsync(printingID).ConfigureAwait(false);
        }

        private CheckedOutSearchCriteria BuildCriteria(int page, int pageSize)
        {
            NormalizeTag();
            return new CheckedOutSearchCriteria
            {
                CardType = CardType,
                Page = page,
                PageSize = pageSize,
                Query = Query,
                RarityName = RarityName,
                SetName = SetName,
                TagID = int.TryParse(Tag, NumberStyles.None, CultureInfo.InvariantCulture, out var tagID) ? tagID : null,
                Untagged = Tag == UNTAGGED_FILTER
            };
        }

        private object BuildFilterRedirect()
        {
            NormalizeTag();
            return new
            {
                cardType = CardType,
                pageNumber = PageNumber,
                pageSize = PageSize,
                query = Query,
                rarityName = RarityName,
                setName = SetName,
                tag = Tag
            };
        }

        /// <summary>Keeps only a valid Tag filter value (untagged or a positive tag ID); anything else means any tag.</summary>
        private void NormalizeTag()
        {
            var tag = Tag?.Trim().ToLowerInvariant();
            if (tag == UNTAGGED_FILTER)
                Tag = UNTAGGED_FILTER;
            else if (int.TryParse(tag, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0)
                Tag = id.ToString(CultureInfo.InvariantCulture);
            else
                Tag = null;
        }

        private async Task<IActionResult> RespondAfterMutationAsync(int printingID)
        {
            if (!Request.IsAjaxRequest())
                return RedirectToPage(BuildFilterRedirect());

            var results = await _cardService.SearchCheckedOutAsync(BuildCriteria(1, int.MaxValue)).ConfigureAwait(false);
            Response.Headers["X-Total-Count"] = results.TotalCount.ToString();

            var match = results.Items.FirstOrDefault(i => i.PrintingID == printingID);
            if (match is null)
                return Content(string.Empty, "text/html");

            var html = await _razorPartialRenderer.RenderPartialAsync(this, "_CheckedOutRow", new CheckedOutRowViewModel
            {
                FilterParams = GetFilterParams(),
                Item = match
            }).ConfigureAwait(false);

            return Content(html, "text/html");
        }

        private IActionResult RespondWithError(SaveResult result)
        {
            var message = string.Join(" ", result.Errors);
            if (Request.IsAjaxRequest())
                return BadRequest(message);

            TempData["Error"] = message;
            return RedirectToPage(BuildFilterRedirect());
        }

        private void SetResultMessage(SaveResult result, string successMessage)
        {
            if (result.Succeeded)
                TempData["Success"] = successMessage;
            else
                TempData["Error"] = string.Join(" ", result.Errors);
        }
    }
}
