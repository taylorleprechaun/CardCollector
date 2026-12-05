using CardCollector.Data.Models;
using CardCollector.Models;
using CardCollector.Pages;
using CardCollector.Services;
using CardCollector.Tests.TestHelpers;
using CardCollector.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Moq;

namespace CardCollector.Tests.Pages
{
    [TestClass]
    public sealed class CheckedOutModelTests
    {
        private Mock<ICardService> _cardServiceMock = null!;
        private Mock<ICheckoutTagService> _checkoutTagServiceMock = null!;
        private Mock<IRazorPartialRenderer> _razorPartialRendererMock = null!;

        [TestMethod]
        public void ActiveFilterCount_TagAndRarityFilters_CountsBoth()
        {
            var page = CreatePage();
            page.RarityName = "Ultra Rare";
            page.Tag = CheckedOutModel.UNTAGGED_FILTER;

            Assert.AreEqual(2, page.ActiveFilterCount);
            Assert.IsTrue(page.HasActiveFilters);
        }

        [TestMethod]
        public void GetPaginationParams_TagFilter_IncludesTag()
        {
            var page = CreatePage();
            page.Tag = "7";

            var result = page.GetPaginationParams();

            Assert.AreEqual("7", result["tag"]);
        }

        [TestMethod]
        [DataRow("abc", DisplayName = "Not a number")]
        [DataRow("-3", DisplayName = "Negative ID")]
        [DataRow("0", DisplayName = "Zero ID")]
        public async Task OnGetAsync_InvalidTagFilter_SearchesWithoutTagFilter(string tag)
        {
            CheckedOutSearchCriteria? captured = null;
            _cardServiceMock.Setup(s => s.SearchCheckedOutAsync(It.IsAny<CheckedOutSearchCriteria>()))
                .Callback<CheckedOutSearchCriteria>(c => captured = c)
                .ReturnsAsync(new PagedResult<CheckedOutCardViewModel>());
            var page = CreatePage();
            page.Tag = tag;

            await page.OnGetAsync();

            Assert.IsNull(captured!.TagID);
            Assert.IsFalse(captured.Untagged);
            Assert.IsNull(page.Tag);
        }

        [TestMethod]
        public async Task OnGetAsync_LoadsTagsAndFilterOptions()
        {
            _cardServiceMock.Setup(s => s.SearchCheckedOutAsync(It.IsAny<CheckedOutSearchCriteria>()))
                .ReturnsAsync(new PagedResult<CheckedOutCardViewModel>());
            _cardServiceMock.Setup(s => s.GetOwnedFilterOptionsAsync()).ReturnsAsync((["Legend of Blue Eyes White Dragon"], ["Ultra Rare"]));
            _checkoutTagServiceMock.Setup(s => s.GetAllAsync()).ReturnsAsync([new CheckoutTagSummary(7, "Staples", 2)]);
            var page = CreatePage();

            await page.OnGetAsync();

            Assert.AreEqual("Staples", page.AvailableTags.Single().Name);
            CollectionAssert.AreEqual(new[] { "Legend of Blue Eyes White Dragon" }, page.AvailableSetNames.ToArray());
            CollectionAssert.AreEqual(new[] { "Ultra Rare" }, page.AvailableRarityNames.ToArray());
        }

        [TestMethod]
        public async Task OnGetAsync_PopulatesResultsFromCardService()
        {
            _cardServiceMock.Setup(s => s.SearchCheckedOutAsync(It.IsAny<CheckedOutSearchCriteria>()))
                .ReturnsAsync(new PagedResult<CheckedOutCardViewModel> { TotalCount = 3 });
            var page = CreatePage();

            await page.OnGetAsync();

            Assert.AreEqual(3, page.Results.TotalCount);
        }

        [TestMethod]
        [DataRow("7", 7, false, DisplayName = "Tag ID")]
        [DataRow("UNTAGGED", null, true, DisplayName = "Untagged, any case")]
        public async Task OnGetAsync_TagFilter_PassesItToTheSearch(string tag, int? expectedTagID, bool expectedUntagged)
        {
            CheckedOutSearchCriteria? captured = null;
            _cardServiceMock.Setup(s => s.SearchCheckedOutAsync(It.IsAny<CheckedOutSearchCriteria>()))
                .Callback<CheckedOutSearchCriteria>(c => captured = c)
                .ReturnsAsync(new PagedResult<CheckedOutCardViewModel>());
            var page = CreatePage();
            page.Tag = tag;

            await page.OnGetAsync();

            Assert.AreEqual(expectedTagID, captured!.TagID);
            Assert.AreEqual(expectedUntagged, captured.Untagged);
        }

        [TestMethod]
        public async Task OnGetManageTagsAsync_RendersTagListWithCurrentFilters()
        {
            ManageTagsViewModel? rendered = null;
            _checkoutTagServiceMock.Setup(s => s.GetAllAsync()).ReturnsAsync([new CheckoutTagSummary(7, "Staples", 2)]);
            _razorPartialRendererMock
                .Setup(r => r.RenderPartialAsync(It.IsAny<PageModel>(), "_ManageTagsList", It.IsAny<ManageTagsViewModel>()))
                .Callback<PageModel, string, object>((_, _, model) => rendered = (ManageTagsViewModel)model)
                .ReturnsAsync("<ul>tags</ul>");
            var page = CreatePage(isAjax: true);
            page.Tag = CheckedOutModel.UNTAGGED_FILTER;

            var result = await page.OnGetManageTagsAsync() as ContentResult;

            Assert.AreEqual("<ul>tags</ul>", result!.Content);
            Assert.AreEqual("Staples", rendered!.Tags.Single().Name);
            StringAssert.Contains(rendered.FilterParams, "tag=untagged");
        }

        [TestMethod]
        public async Task OnGetTagChoicesAsync_RendersEveryTag()
        {
            _checkoutTagServiceMock.Setup(s => s.GetAllAsync()).ReturnsAsync([new CheckoutTagSummary(7, "Staples", 2)]);
            _razorPartialRendererMock
                .Setup(r => r.RenderPartialAsync(It.IsAny<PageModel>(), "_TagChoices", It.IsAny<object>()))
                .ReturnsAsync("<fieldset>choices</fieldset>");
            var page = CreatePage(isAjax: true);

            var result = await page.OnGetTagChoicesAsync() as ContentResult;

            Assert.AreEqual("<fieldset>choices</fieldset>", result!.Content);
        }

        [TestMethod]
        public async Task OnPostAddCardTagAsync_InvalidNameAjax_ReturnsBadRequest()
        {
            _checkoutTagServiceMock.Setup(s => s.AddTagToCheckoutAsync(101, "  "))
                .ReturnsAsync((SaveResult.Failure(["Tag name is required."]), null));
            var page = CreatePage(isAjax: true);

            var result = await page.OnPostAddCardTagAsync(101, "  ");

            Assert.IsInstanceOfType<BadRequestObjectResult>(result);
        }

        [TestMethod]
        public async Task OnPostAddCardTagAsync_Success_ReturnsRowAndSendsTheAppliedTag()
        {
            _checkoutTagServiceMock.Setup(s => s.AddTagToCheckoutAsync(101, "Snake-Eye"))
                .ReturnsAsync((SaveResult.Success(), new CheckoutTag { ID = 8, Name = "Snake-Eye" }));
            _cardServiceMock.Setup(s => s.SearchCheckedOutAsync(It.IsAny<CheckedOutSearchCriteria>()))
                .ReturnsAsync(new PagedResult<CheckedOutCardViewModel>
                {
                    TotalCount = 1,
                    Items = [new CheckedOutCardViewModel { CardID = 10, PrintingID = 101 }]
                });
            _razorPartialRendererMock
                .Setup(r => r.RenderPartialAsync(It.IsAny<PageModel>(), "_CheckedOutRow", It.IsAny<CheckedOutRowViewModel>()))
                .ReturnsAsync("<div>row</div>");
            var page = CreatePage(isAjax: true);

            var result = await page.OnPostAddCardTagAsync(101, "Snake-Eye") as ContentResult;

            Assert.AreEqual("<div>row</div>", result!.Content);
            var header = Uri.UnescapeDataString(page.HttpContext.Response.Headers[CheckedOutModel.ADDED_TAG_HEADER].ToString());
            Assert.AreEqual("{\"id\":8,\"name\":\"Snake-Eye\"}", header);
        }

        [TestMethod]
        public async Task OnPostAddTagAsync_Invalid_SetsErrorMessageAndRedirects()
        {
            _checkoutTagServiceMock.Setup(s => s.AddAsync("  ")).ReturnsAsync(SaveResult.Failure(["Tag name is required."]));
            var page = CreatePage();

            var result = await page.OnPostAddTagAsync("  ");

            Assert.IsInstanceOfType<RedirectToPageResult>(result);
            Assert.AreEqual("Tag name is required.", page.TempData["Error"]);
        }

        [TestMethod]
        public async Task OnPostAddTagAsync_Valid_SetsSuccessMessageAndKeepsFilters()
        {
            _checkoutTagServiceMock.Setup(s => s.AddAsync("Staples")).ReturnsAsync(SaveResult.Success());
            var page = CreatePage();
            page.Tag = CheckedOutModel.UNTAGGED_FILTER;

            var result = await page.OnPostAddTagAsync("Staples") as RedirectToPageResult;

            Assert.AreEqual("Tag added.", page.TempData["Success"]);
            Assert.AreEqual(CheckedOutModel.UNTAGGED_FILTER, result!.RouteValues!["tag"]);
        }

        [TestMethod]
        public async Task OnPostCheckInAsync_AjaxWithMatch_ReturnsRenderedPartialAndSetsHeader()
        {
            _cardServiceMock.Setup(s => s.SearchCheckedOutAsync(It.IsAny<CheckedOutSearchCriteria>()))
                .ReturnsAsync(new PagedResult<CheckedOutCardViewModel>
                {
                    TotalCount = 1,
                    Items = [new CheckedOutCardViewModel { CardID = 10, PrintingID = 101, SetCode = "LOB-EN001", RarityName = "Ultra Rare" }]
                });
            _razorPartialRendererMock
                .Setup(r => r.RenderPartialAsync(It.IsAny<PageModel>(), "_CheckedOutRow", It.IsAny<CheckedOutRowViewModel>()))
                .ReturnsAsync("<div>row</div>");
            var page = CreatePage(isAjax: true);

            var result = await page.OnPostCheckInAsync(101) as ContentResult;

            Assert.AreEqual("<div>row</div>", result!.Content);
            Assert.AreEqual("1", (string?)page.HttpContext.Response.Headers["X-Total-Count"]);
        }

        [TestMethod]
        public async Task OnPostCheckInAsync_AjaxWithNoMatchingRow_ReturnsEmptyContent()
        {
            _cardServiceMock.Setup(s => s.SearchCheckedOutAsync(It.IsAny<CheckedOutSearchCriteria>()))
                .ReturnsAsync(new PagedResult<CheckedOutCardViewModel>());
            var page = CreatePage(isAjax: true);

            var result = await page.OnPostCheckInAsync(101) as ContentResult;

            Assert.AreEqual(string.Empty, result!.Content);
        }

        [TestMethod]
        public async Task OnPostCheckInAsync_ChecksInAndRedirectsWhenNotAjax()
        {
            _cardServiceMock.Setup(s => s.SearchCheckedOutAsync(It.IsAny<CheckedOutSearchCriteria>()))
                .ReturnsAsync(new PagedResult<CheckedOutCardViewModel>());
            var page = CreatePage(isAjax: false);

            var result = await page.OnPostCheckInAsync(101);

            _cardServiceMock.Verify(s => s.CheckInCardAsync(101), Times.Once);
            Assert.IsInstanceOfType<RedirectToPageResult>(result);
        }

        [TestMethod]
        public async Task OnPostCheckOutAsync_QuantityAtLeastOne_ChecksOutCard()
        {
            _cardServiceMock.Setup(s => s.SearchCheckedOutAsync(It.IsAny<CheckedOutSearchCriteria>()))
                .ReturnsAsync(new PagedResult<CheckedOutCardViewModel>());
            var page = CreatePage(isAjax: false);

            await page.OnPostCheckOutAsync(101, 2);

            _cardServiceMock.Verify(s => s.CheckOutCardAsync(101, 2), Times.Once);
        }

        [TestMethod]
        public async Task OnPostCheckOutAsync_QuantityIsZero_DoesNotCheckOutCard()
        {
            _cardServiceMock.Setup(s => s.SearchCheckedOutAsync(It.IsAny<CheckedOutSearchCriteria>()))
                .ReturnsAsync(new PagedResult<CheckedOutCardViewModel>());
            var page = CreatePage(isAjax: false);

            await page.OnPostCheckOutAsync(101, 0);

            _cardServiceMock.Verify(s => s.CheckOutCardAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
        }

        [TestMethod]
        public async Task OnPostCheckOutAsync_RarityFilterActiveAndRowRarityDiffers_FilterSurvivesRedirect()
        {
            _cardServiceMock.Setup(s => s.SearchCheckedOutAsync(It.IsAny<CheckedOutSearchCriteria>()))
                .ReturnsAsync(new PagedResult<CheckedOutCardViewModel>());
            var page = CreatePage(isAjax: false);
            page.RarityName = "Ultra Rare";

            var result = await page.OnPostCheckOutAsync(102, 2) as RedirectToPageResult;

            Assert.AreEqual("Ultra Rare", result!.RouteValues!["rarityName"]);
        }

        [TestMethod]
        public async Task OnPostDeleteTagAsync_DeletedTagIsTheActiveFilter_ClearsTheFilter()
        {
            _checkoutTagServiceMock.Setup(s => s.DeleteAsync(7)).ReturnsAsync(true);
            var page = CreatePage();
            page.Tag = "7";

            var result = await page.OnPostDeleteTagAsync(7) as RedirectToPageResult;

            Assert.AreEqual("Tag deleted.", page.TempData["Success"]);
            Assert.IsNull(result!.RouteValues!["tag"]);
        }

        [TestMethod]
        public async Task OnPostDeleteTagAsync_NoSuchTag_SetsErrorMessage()
        {
            _checkoutTagServiceMock.Setup(s => s.DeleteAsync(7)).ReturnsAsync(false);
            var page = CreatePage();

            await page.OnPostDeleteTagAsync(7);

            Assert.AreEqual("That tag no longer exists.", page.TempData["Error"]);
        }

        [TestMethod]
        public async Task OnPostDeleteTagAsync_OtherTagIsTheActiveFilter_KeepsTheFilter()
        {
            _checkoutTagServiceMock.Setup(s => s.DeleteAsync(7)).ReturnsAsync(true);
            var page = CreatePage();
            page.Tag = "8";

            var result = await page.OnPostDeleteTagAsync(7) as RedirectToPageResult;

            Assert.AreEqual("8", result!.RouteValues!["tag"]);
        }

        [TestMethod]
        public async Task OnPostRemoveCardTagAsync_RemovesTagAndReturnsRow()
        {
            _cardServiceMock.Setup(s => s.SearchCheckedOutAsync(It.IsAny<CheckedOutSearchCriteria>()))
                .ReturnsAsync(new PagedResult<CheckedOutCardViewModel>
                {
                    TotalCount = 1,
                    Items = [new CheckedOutCardViewModel { CardID = 10, PrintingID = 101 }]
                });
            _razorPartialRendererMock
                .Setup(r => r.RenderPartialAsync(It.IsAny<PageModel>(), "_CheckedOutRow", It.IsAny<CheckedOutRowViewModel>()))
                .ReturnsAsync("<div>row</div>");
            var page = CreatePage(isAjax: true);

            var result = await page.OnPostRemoveCardTagAsync(101, 7) as ContentResult;

            _checkoutTagServiceMock.Verify(s => s.RemoveTagFromCheckoutAsync(101, 7), Times.Once);
            Assert.AreEqual("<div>row</div>", result!.Content);
        }

        [TestMethod]
        public async Task OnPostRenameTagAsync_Duplicate_SetsErrorMessage()
        {
            _checkoutTagServiceMock.Setup(s => s.RenameAsync(7, "Staples"))
                .ReturnsAsync(SaveResult.Failure(["A tag named \"Staples\" already exists."]));
            var page = CreatePage();

            await page.OnPostRenameTagAsync(7, "Staples");

            Assert.AreEqual("A tag named \"Staples\" already exists.", page.TempData["Error"]);
        }

        [TestMethod]
        public async Task OnPostRenameTagAsync_Valid_SetsSuccessMessage()
        {
            _checkoutTagServiceMock.Setup(s => s.RenameAsync(7, "Hand Traps")).ReturnsAsync(SaveResult.Success());
            var page = CreatePage();

            await page.OnPostRenameTagAsync(7, "Hand Traps");

            Assert.AreEqual("Tag renamed.", page.TempData["Success"]);
        }

        [TestMethod]
        public async Task OnPostSetTagsAsync_AjaxRowNoLongerMatchesUntaggedFilter_ReturnsEmptyContent()
        {
            CheckedOutSearchCriteria? captured = null;
            _checkoutTagServiceMock.Setup(s => s.SetTagsAsync(101, It.IsAny<IReadOnlyCollection<int>>(), null)).ReturnsAsync(SaveResult.Success());
            _cardServiceMock.Setup(s => s.SearchCheckedOutAsync(It.IsAny<CheckedOutSearchCriteria>()))
                .Callback<CheckedOutSearchCriteria>(c => captured = c)
                .ReturnsAsync(new PagedResult<CheckedOutCardViewModel>());
            var page = CreatePage(isAjax: true);
            page.Tag = CheckedOutModel.UNTAGGED_FILTER;

            var result = await page.OnPostSetTagsAsync(101, [7], null) as ContentResult;

            Assert.AreEqual(string.Empty, result!.Content);
            Assert.IsTrue(captured!.Untagged);
        }

        [TestMethod]
        public async Task OnPostSetTagsAsync_AjaxSuccess_ReturnsRenderedRow()
        {
            _checkoutTagServiceMock.Setup(s => s.SetTagsAsync(101, It.IsAny<IReadOnlyCollection<int>>(), null)).ReturnsAsync(SaveResult.Success());
            _cardServiceMock.Setup(s => s.SearchCheckedOutAsync(It.IsAny<CheckedOutSearchCriteria>()))
                .ReturnsAsync(new PagedResult<CheckedOutCardViewModel>
                {
                    TotalCount = 1,
                    Items = [new CheckedOutCardViewModel { CardID = 10, PrintingID = 101, Tags = [new CheckoutTagViewModel(7, "Staples")] }]
                });
            _razorPartialRendererMock
                .Setup(r => r.RenderPartialAsync(It.IsAny<PageModel>(), "_CheckedOutRow", It.IsAny<CheckedOutRowViewModel>()))
                .ReturnsAsync("<div>row</div>");
            var page = CreatePage(isAjax: true);

            var result = await page.OnPostSetTagsAsync(101, [7], null) as ContentResult;

            Assert.AreEqual("<div>row</div>", result!.Content);
        }

        [TestMethod]
        public async Task OnPostSetTagsAsync_InvalidNewTagAjax_ReturnsBadRequest()
        {
            _checkoutTagServiceMock.Setup(s => s.SetTagsAsync(101, It.IsAny<IReadOnlyCollection<int>>(), "x"))
                .ReturnsAsync(SaveResult.Failure(["Tag name must be 50 characters or fewer."]));
            var page = CreatePage(isAjax: true);

            var result = await page.OnPostSetTagsAsync(101, null, "x");

            Assert.IsInstanceOfType<BadRequestObjectResult>(result);
        }

        [TestMethod]
        public async Task OnPostSetTagsAsync_InvalidNewTagNotAjax_SetsErrorAndRedirects()
        {
            _checkoutTagServiceMock.Setup(s => s.SetTagsAsync(101, It.IsAny<IReadOnlyCollection<int>>(), "x"))
                .ReturnsAsync(SaveResult.Failure(["Tag name must be 50 characters or fewer."]));
            var page = CreatePage();

            var result = await page.OnPostSetTagsAsync(101, null, "x");

            Assert.IsInstanceOfType<RedirectToPageResult>(result);
            Assert.AreEqual("Tag name must be 50 characters or fewer.", page.TempData["Error"]);
        }

        [TestMethod]
        public async Task OnPostSetTagsAsync_NotAjax_RedirectsKeepingTagFilter()
        {
            _checkoutTagServiceMock.Setup(s => s.SetTagsAsync(101, It.IsAny<IReadOnlyCollection<int>>(), "Staples")).ReturnsAsync(SaveResult.Success());
            var page = CreatePage();
            page.Tag = "7";

            var result = await page.OnPostSetTagsAsync(101, [], "Staples") as RedirectToPageResult;

            Assert.AreEqual("7", result!.RouteValues!["tag"]);
        }

        [TestInitialize]
        public void Setup()
        {
            _cardServiceMock = new Mock<ICardService>();
            _cardServiceMock.Setup(s => s.GetOwnedFilterOptionsAsync()).ReturnsAsync(([], []));
            _checkoutTagServiceMock = new Mock<ICheckoutTagService>();
            _checkoutTagServiceMock.Setup(s => s.GetAllAsync()).ReturnsAsync([]);
            _razorPartialRendererMock = new Mock<IRazorPartialRenderer>();
        }

        private CheckedOutModel CreatePage(bool isAjax = false)
        {
            var page = new CheckedOutModel(_cardServiceMock.Object, _checkoutTagServiceMock.Object, _razorPartialRendererMock.Object);
            PageContextFactory.Attach(page, httpContext =>
            {
                if (isAjax)
                    httpContext.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
            });
            return page;
        }
    }
}
