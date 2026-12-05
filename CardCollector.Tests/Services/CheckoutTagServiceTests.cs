using CardCollector.Data;
using CardCollector.Data.Models;
using CardCollector.Repository;
using CardCollector.Services;
using CardCollector.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;

namespace CardCollector.Tests.Services
{
    [TestClass]
    public sealed class CheckoutTagServiceTests
    {
        [TestMethod]
        public async Task AddAsync_BlankName_ReturnsErrorAndPersistsNothing()
        {
            using var context = InMemoryDbContextFactory.Create();
            var service = CreateService(context);

            var result = await service.AddAsync("   ");

            Assert.IsFalse(result.Succeeded);
            CollectionAssert.Contains(result.Errors.ToArray(), "Tag name is required.");
            Assert.AreEqual(0, await context.CheckoutTags.CountAsync());
        }

        [TestMethod]
        public async Task AddAsync_DuplicateNameDifferingOnlyByCase_ReturnsDuplicateError()
        {
            using var context = InMemoryDbContextFactory.Create();
            var service = CreateService(context);
            await service.AddAsync("Staples");

            var result = await service.AddAsync("staples");

            Assert.IsFalse(result.Succeeded);
            CollectionAssert.Contains(result.Errors.ToArray(), "A tag named \"Staples\" already exists.");
        }

        [TestMethod]
        public async Task AddAsync_ValidName_PersistsTrimmedName()
        {
            using var context = InMemoryDbContextFactory.Create();
            var service = CreateService(context);

            var result = await service.AddAsync("  Staples ");

            Assert.IsTrue(result.Succeeded);
            Assert.AreEqual("Staples", (await context.CheckoutTags.SingleAsync()).Name);
        }

        [TestMethod]
        public async Task AddTagToCheckoutAsync_ExistingNameDifferingByCase_ReusesTag()
        {
            using var context = InMemoryDbContextFactory.Create();
            var (service, staplesID) = await SeedCheckoutAsync(context);

            var (result, tag) = await service.AddTagToCheckoutAsync(101, " STAPLES ");

            Assert.IsTrue(result.Succeeded);
            Assert.AreEqual(staplesID, tag!.ID);
            Assert.AreEqual(1, await context.CheckoutTags.CountAsync());
            Assert.AreEqual(staplesID, (await context.CheckedOutCardTags.SingleAsync()).CheckoutTagID);
        }

        [TestMethod]
        public async Task AddTagToCheckoutAsync_InvalidName_ChangesNothing()
        {
            using var context = InMemoryDbContextFactory.Create();
            var (service, _) = await SeedCheckoutAsync(context);

            var (result, tag) = await service.AddTagToCheckoutAsync(101, "   ");

            Assert.IsFalse(result.Succeeded);
            Assert.IsFalse(result.NotFound);
            Assert.IsNull(tag);
            Assert.AreEqual(0, await context.CheckedOutCardTags.CountAsync());
        }

        [TestMethod]
        public async Task AddTagToCheckoutAsync_NewName_CreatesTagAndAddsIt()
        {
            using var context = InMemoryDbContextFactory.Create();
            var (service, _) = await SeedCheckoutAsync(context);

            var (result, tag) = await service.AddTagToCheckoutAsync(101, "Snake-Eye");

            Assert.IsTrue(result.Succeeded);
            Assert.AreEqual("Snake-Eye", tag!.Name);
            Assert.AreEqual(2, await context.CheckoutTags.CountAsync());
            Assert.AreEqual(tag.ID, (await context.CheckedOutCardTags.SingleAsync()).CheckoutTagID);
        }

        [TestMethod]
        public async Task AddTagToCheckoutAsync_NotCheckedOut_ReturnsNotFoundAndCreatesNoTag()
        {
            using var context = InMemoryDbContextFactory.Create();
            var service = CreateService(context);

            var (result, tag) = await service.AddTagToCheckoutAsync(101, "Staples");

            Assert.IsTrue(result.NotFound);
            Assert.IsNull(tag);
            Assert.AreEqual(0, await context.CheckoutTags.CountAsync());
        }

        [TestMethod]
        public async Task DeleteAsync_ExistingTag_ReturnsTrue()
        {
            using var context = InMemoryDbContextFactory.Create();
            var service = CreateService(context);
            await service.AddAsync("Staples");
            var id = (await context.CheckoutTags.SingleAsync()).ID;

            var result = await service.DeleteAsync(id);

            Assert.IsTrue(result);
            Assert.AreEqual(0, (await service.GetAllAsync()).Count);
        }

        [TestMethod]
        public async Task RemoveTagFromCheckoutAsync_TagOnCheckout_RemovesIt()
        {
            using var context = InMemoryDbContextFactory.Create();
            var (service, staplesID) = await SeedCheckoutAsync(context);
            await service.AddTagToCheckoutAsync(101, "Staples");

            var result = await service.RemoveTagFromCheckoutAsync(101, staplesID);

            Assert.IsTrue(result);
            Assert.AreEqual(0, await context.CheckedOutCardTags.CountAsync());
        }

        [TestMethod]
        public async Task RenameAsync_CaseChangeOfOwnName_Succeeds()
        {
            using var context = InMemoryDbContextFactory.Create();
            var service = CreateService(context);
            await service.AddAsync("staples");
            var id = (await context.CheckoutTags.SingleAsync()).ID;

            var result = await service.RenameAsync(id, "Staples");

            Assert.IsTrue(result.Succeeded);
            Assert.AreEqual("Staples", (await context.CheckoutTags.SingleAsync()).Name);
        }

        [TestMethod]
        public async Task RenameAsync_InvalidName_ReturnsError()
        {
            using var context = InMemoryDbContextFactory.Create();
            var service = CreateService(context);
            await service.AddAsync("Staples");
            var id = (await context.CheckoutTags.SingleAsync()).ID;

            var result = await service.RenameAsync(id, string.Empty);

            Assert.IsFalse(result.Succeeded);
            Assert.AreEqual("Staples", (await context.CheckoutTags.SingleAsync()).Name);
        }

        [TestMethod]
        public async Task RenameAsync_NameTakenByAnotherTag_ReturnsDuplicateError()
        {
            using var context = InMemoryDbContextFactory.Create();
            var service = CreateService(context);
            await service.AddAsync("Staples");
            await service.AddAsync("Snake-Eye");
            var snakeEyeID = (await context.CheckoutTags.SingleAsync(t => t.Name == "Snake-Eye")).ID;

            var result = await service.RenameAsync(snakeEyeID, "STAPLES");

            Assert.IsFalse(result.Succeeded);
            CollectionAssert.Contains(result.Errors.ToArray(), "A tag named \"Staples\" already exists.");
        }

        [TestMethod]
        public async Task RenameAsync_NoSuchTag_ReturnsNotFound()
        {
            using var context = InMemoryDbContextFactory.Create();
            var service = CreateService(context);

            var result = await service.RenameAsync(999, "Staples");

            Assert.IsTrue(result.NotFound);
        }

        [TestMethod]
        public async Task SetTagsAsync_InvalidNewTagName_ChangesNothing()
        {
            using var context = InMemoryDbContextFactory.Create();
            var (service, staplesID) = await SeedCheckoutAsync(context);

            var result = await service.SetTagsAsync(101, [staplesID], new string('a', 51));

            Assert.IsFalse(result.Succeeded);
            Assert.IsFalse(result.NotFound);
            Assert.AreEqual(0, await context.CheckedOutCardTags.CountAsync());
            Assert.AreEqual(1, await context.CheckoutTags.CountAsync());
        }

        [TestMethod]
        public async Task SetTagsAsync_NewTagNameMatchesExistingTag_ReusesIt()
        {
            using var context = InMemoryDbContextFactory.Create();
            var (service, staplesID) = await SeedCheckoutAsync(context);

            var result = await service.SetTagsAsync(101, [], " staples ");

            Assert.IsTrue(result.Succeeded);
            Assert.AreEqual(1, await context.CheckoutTags.CountAsync());
            Assert.AreEqual(staplesID, (await context.CheckedOutCardTags.SingleAsync()).CheckoutTagID);
        }

        [TestMethod]
        public async Task SetTagsAsync_NewTagNameWithSelectedTags_CreatesTagAndAppliesBoth()
        {
            using var context = InMemoryDbContextFactory.Create();
            var (service, staplesID) = await SeedCheckoutAsync(context);

            var result = await service.SetTagsAsync(101, [staplesID], "Snake-Eye");

            Assert.IsTrue(result.Succeeded);
            var tagNames = await context.CheckedOutCardTags.Select(t => t.CheckoutTag!.Name).OrderBy(n => n).ToListAsync();
            CollectionAssert.AreEqual(new[] { "Snake-Eye", "Staples" }, tagNames.ToArray());
        }

        [TestMethod]
        public async Task SetTagsAsync_NotCheckedOut_ReturnsNotFound()
        {
            using var context = InMemoryDbContextFactory.Create();
            var service = CreateService(context);

            var result = await service.SetTagsAsync(101, [], "Staples");

            Assert.IsTrue(result.NotFound);
            Assert.AreEqual(0, await context.CheckoutTags.CountAsync());
        }

        [TestMethod]
        public async Task SetTagsAsync_NullTagIDs_ThrowsArgumentNullException()
        {
            using var context = InMemoryDbContextFactory.Create();
            var service = CreateService(context);

            await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => service.SetTagsAsync(101, null!, null));
        }

        private static CheckoutTagService CreateService(AppDBContext context) =>
            new(new CheckedOutRepository(context), new CheckoutTagRepository(context));

        private static async Task<(CheckoutTagService Service, int StaplesID)> SeedCheckoutAsync(AppDBContext context)
        {
            CatalogTestData.SeedPrintings(context, (101, 10));
            var staples = new CheckoutTag { Name = "Staples" };
            context.CheckoutTags.Add(staples);
            context.CheckedOutCards.Add(new CheckedOutCard { CatalogPrintingID = 101 });
            await context.SaveChangesAsync();
            return (CreateService(context), staples.ID);
        }
    }
}
