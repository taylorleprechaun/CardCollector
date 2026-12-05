using CardCollector.Data.Models;
using CardCollector.Repository;
using CardCollector.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;

namespace CardCollector.Tests.Repository
{
    [TestClass]
    public sealed class CheckoutTagRepositoryTests
    {
        [TestMethod]
        public async Task AddAsync_DuplicateNameDifferingOnlyByCase_ThrowsOnUniqueIndex()
        {
            var (context, connection) = InMemoryDbContextFactory.CreateSqlite();
            using (connection)
            using (context)
            {
                var repository = new CheckoutTagRepository(context);
                await repository.AddAsync(new CheckoutTag { Name = "Staples" });

                await Assert.ThrowsExactlyAsync<DbUpdateException>(() => repository.AddAsync(new CheckoutTag { Name = "STAPLES" }));
            }
        }

        [TestMethod]
        public async Task AddAsync_NullTag_ThrowsArgumentNullException()
        {
            using var context = InMemoryDbContextFactory.Create();
            var repository = new CheckoutTagRepository(context);

            await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => repository.AddAsync(null!));
        }

        [TestMethod]
        public async Task DeleteAsync_NoSuchTag_ReturnsFalse()
        {
            using var context = InMemoryDbContextFactory.Create();
            var repository = new CheckoutTagRepository(context);

            var result = await repository.DeleteAsync(999);

            Assert.IsFalse(result);
        }

        [TestMethod]
        public async Task DeleteAsync_TagOnACheckout_RemovesTagAndLinkButKeepsCheckout()
        {
            var (context, connection) = InMemoryDbContextFactory.CreateSqlite();
            using (connection)
            using (context)
            {
                CatalogTestData.SeedSqlitePrintings(context, 101);
                var staples = new CheckoutTag { Name = "Staples" };
                context.CheckedOutCards.Add(new CheckedOutCard { CatalogPrintingID = 101, Tags = [new CheckedOutCardTag { CheckoutTag = staples }] });
                await context.SaveChangesAsync();
                context.ChangeTracker.Clear();
                var repository = new CheckoutTagRepository(context);

                var result = await repository.DeleteAsync(staples.ID);

                Assert.IsTrue(result);
                Assert.AreEqual(0, await context.CheckoutTags.CountAsync());
                Assert.AreEqual(0, await context.CheckedOutCardTags.CountAsync());
                Assert.AreEqual(1, await context.CheckedOutCards.CountAsync());
            }
        }

        [TestMethod]
        public async Task GetAllAsync_SortsByNameIgnoringCaseAndCountsCheckouts()
        {
            using var context = InMemoryDbContextFactory.Create();
            CatalogTestData.SeedPrintings(context, (101, 10), (102, 10));
            var snakeEye = new CheckoutTag { Name = "snake-Eye" };
            var staples = new CheckoutTag { Name = "Staples" };
            context.CheckoutTags.AddRange(staples, snakeEye, new CheckoutTag { Name = "Branded" });
            context.CheckedOutCards.AddRange(
                new CheckedOutCard { CatalogPrintingID = 101, Tags = [new CheckedOutCardTag { CheckoutTag = staples }] },
                new CheckedOutCard { CatalogPrintingID = 102, Tags = [new CheckedOutCardTag { CheckoutTag = staples }, new CheckedOutCardTag { CheckoutTag = snakeEye }] });
            await context.SaveChangesAsync();
            var repository = new CheckoutTagRepository(context);

            var result = await repository.GetAllAsync();

            CollectionAssert.AreEqual(new[] { "Branded", "snake-Eye", "Staples" }, result.Select(t => t.Name).ToArray());
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, result.Select(t => t.CardCount).ToArray());
        }

        [TestMethod]
        public async Task GetByNameAsync_NameDiffersOnlyByCase_ReturnsTag()
        {
            using var context = InMemoryDbContextFactory.Create();
            var repository = new CheckoutTagRepository(context);
            await repository.AddAsync(new CheckoutTag { Name = "Staples" });

            var result = await repository.GetByNameAsync("staples");

            Assert.AreEqual("Staples", result!.Name);
        }

        [TestMethod]
        public async Task GetByNameAsync_NoMatch_ReturnsNull()
        {
            using var context = InMemoryDbContextFactory.Create();
            var repository = new CheckoutTagRepository(context);

            var result = await repository.GetByNameAsync("Staples");

            Assert.IsNull(result);
        }

        [TestMethod]
        public async Task RenameAsync_ExistingTag_UpdatesName()
        {
            using var context = InMemoryDbContextFactory.Create();
            var repository = new CheckoutTagRepository(context);
            var tag = new CheckoutTag { Name = "Staples" };
            await repository.AddAsync(tag);

            var result = await repository.RenameAsync(tag.ID, "Hand Traps");

            Assert.IsTrue(result);
            Assert.AreEqual("Hand Traps", (await context.CheckoutTags.SingleAsync()).Name);
        }

        [TestMethod]
        public async Task RenameAsync_NoSuchTag_ReturnsFalse()
        {
            using var context = InMemoryDbContextFactory.Create();
            var repository = new CheckoutTagRepository(context);

            var result = await repository.RenameAsync(999, "Hand Traps");

            Assert.IsFalse(result);
        }
    }
}
