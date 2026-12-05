using CardCollector.Data.Models;
using CardCollector.Repository;
using CardCollector.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;

namespace CardCollector.Tests.Repository
{
    [TestClass]
    public sealed class CheckedOutRepositoryTests
    {
        [TestMethod]
        public async Task AddAsync_NullEntry_ThrowsArgumentNullException()
        {
            using var context = InMemoryDbContextFactory.Create();
            var repository = new CheckedOutRepository(context);

            await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => repository.AddAsync(null!));
        }

        [TestMethod]
        public async Task AddAsync_ThenGetAsync_RoundTrips()
        {
            using var context = InMemoryDbContextFactory.Create();
            CatalogTestData.SeedPrintings(context, (101, 10));
            var repository = new CheckedOutRepository(context);
            await repository.AddAsync(new CheckedOutCard { CatalogPrintingID = 101, Quantity = 2 });

            var result = await repository.GetAsync(101);

            Assert.AreEqual(2, result!.Quantity);
        }

        [TestMethod]
        public async Task AddTagAsync_TagAlreadyOnCheckout_ReturnsTrueWithoutDuplicating()
        {
            using var context = InMemoryDbContextFactory.Create();
            CatalogTestData.SeedPrintings(context, (101, 10));
            var staples = new CheckoutTag { Name = "Staples" };
            context.CheckedOutCards.Add(new CheckedOutCard { CatalogPrintingID = 101, Tags = [new CheckedOutCardTag { CheckoutTag = staples }] });
            await context.SaveChangesAsync();
            var repository = new CheckedOutRepository(context);

            var result = await repository.AddTagAsync(101, staples.ID);

            Assert.IsTrue(result);
            Assert.AreEqual(1, await context.CheckedOutCardTags.CountAsync());
        }

        [TestMethod]
        public async Task AddTagAsync_TagNotOnCheckout_AddsIt()
        {
            using var context = InMemoryDbContextFactory.Create();
            CatalogTestData.SeedPrintings(context, (101, 10));
            var staples = new CheckoutTag { Name = "Staples" };
            context.CheckoutTags.Add(staples);
            context.CheckedOutCards.Add(new CheckedOutCard { CatalogPrintingID = 101 });
            await context.SaveChangesAsync();
            var repository = new CheckedOutRepository(context);

            var result = await repository.AddTagAsync(101, staples.ID);

            Assert.IsTrue(result);
            Assert.AreEqual(staples.ID, (await context.CheckedOutCardTags.SingleAsync()).CheckoutTagID);
        }

        [TestMethod]
        public async Task AddTagAsync_UnknownTagOrNotCheckedOut_ReturnsFalse()
        {
            using var context = InMemoryDbContextFactory.Create();
            CatalogTestData.SeedPrintings(context, (101, 10));
            var staples = new CheckoutTag { Name = "Staples" };
            context.CheckoutTags.Add(staples);
            context.CheckedOutCards.Add(new CheckedOutCard { CatalogPrintingID = 101 });
            await context.SaveChangesAsync();
            var repository = new CheckedOutRepository(context);

            Assert.IsFalse(await repository.AddTagAsync(101, 999));
            Assert.IsFalse(await repository.AddTagAsync(102, staples.ID));
            Assert.AreEqual(0, await context.CheckedOutCardTags.CountAsync());
        }

        [TestMethod]
        public async Task GetAllAsync_OrdersByCheckedOutDateDescending()
        {
            using var context = InMemoryDbContextFactory.Create();
            CatalogTestData.SeedPrintings(context, (101, 1), (201, 2));
            var repository = new CheckedOutRepository(context);
            await repository.AddAsync(new CheckedOutCard { CatalogPrintingID = 101, CheckedOutDate = new DateTime(2020, 1, 1) });
            await repository.AddAsync(new CheckedOutCard { CatalogPrintingID = 201, CheckedOutDate = new DateTime(2026, 1, 1) });

            var result = await repository.GetAllAsync();

            Assert.AreEqual(201, result[0].CatalogPrintingID);
        }

        [TestMethod]
        public async Task GetAllAsync_TaggedCheckout_LoadsTagsWithNames()
        {
            using var context = InMemoryDbContextFactory.Create();
            CatalogTestData.SeedPrintings(context, (101, 10));
            context.CheckedOutCards.Add(new CheckedOutCard
            {
                CatalogPrintingID = 101,
                Tags = [new CheckedOutCardTag { CheckoutTag = new CheckoutTag { Name = "Staples" } }]
            });
            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();
            var repository = new CheckedOutRepository(context);

            var result = await repository.GetAllAsync();

            Assert.AreEqual("Staples", result.Single().Tags.Single().CheckoutTag!.Name);
        }

        [TestMethod]
        public async Task GetAsync_OtherPrintingOfSameCard_ReturnsNull()
        {
            using var context = InMemoryDbContextFactory.Create();
            CatalogTestData.SeedPrintings(context, (101, 10));
            var repository = new CheckedOutRepository(context);
            await repository.AddAsync(new CheckedOutCard { CatalogPrintingID = 101, Quantity = 1 });

            var result = await repository.GetAsync(102);

            Assert.IsNull(result);
        }

        [TestMethod]
        public async Task GetCheckedOutLookupAsync_KeyedByPrintingID()
        {
            using var context = InMemoryDbContextFactory.Create();
            CatalogTestData.SeedPrintings(context, (101, 10));
            var repository = new CheckedOutRepository(context);
            var date = new DateTime(2026, 1, 1);
            await repository.AddAsync(new CheckedOutCard { CatalogPrintingID = 101, CheckedOutDate = date, Quantity = 2 });

            var result = await repository.GetCheckedOutLookupAsync();

            Assert.AreEqual((date, 2), result[101]);
        }

        [TestMethod]
        public async Task RemoveAsync_ExistingRecord_RemovesAndReturnsTrue()
        {
            using var context = InMemoryDbContextFactory.Create();
            CatalogTestData.SeedPrintings(context, (101, 10));
            var repository = new CheckedOutRepository(context);
            await repository.AddAsync(new CheckedOutCard { CatalogPrintingID = 101 });

            var result = await repository.RemoveAsync(101);

            Assert.IsTrue(result);
            Assert.IsNull(await repository.GetAsync(101));
        }

        [TestMethod]
        public async Task RemoveAsync_NoSuchRecord_ReturnsFalse()
        {
            using var context = InMemoryDbContextFactory.Create();
            var repository = new CheckedOutRepository(context);

            var result = await repository.RemoveAsync(999);

            Assert.IsFalse(result);
        }

        [TestMethod]
        public async Task RemoveAsync_TaggedCheckout_PrunesTagLinksButKeepsTags()
        {
            var (context, connection) = InMemoryDbContextFactory.CreateSqlite();
            using (connection)
            using (context)
            {
                CatalogTestData.SeedSqlitePrintings(context, 101);
                context.CheckedOutCards.Add(new CheckedOutCard
                {
                    CatalogPrintingID = 101,
                    Tags = [new CheckedOutCardTag { CheckoutTag = new CheckoutTag { Name = "Staples" } }]
                });
                await context.SaveChangesAsync();
                context.ChangeTracker.Clear();
                var repository = new CheckedOutRepository(context);

                await repository.RemoveAsync(101);

                Assert.AreEqual(0, await context.CheckedOutCardTags.CountAsync());
                Assert.AreEqual(1, await context.CheckoutTags.CountAsync());
            }
        }

        [TestMethod]
        public async Task RemoveTagAsync_TagNotOnCheckout_ReturnsFalse()
        {
            using var context = InMemoryDbContextFactory.Create();
            CatalogTestData.SeedPrintings(context, (101, 10));
            context.CheckedOutCards.Add(new CheckedOutCard { CatalogPrintingID = 101 });
            await context.SaveChangesAsync();
            var repository = new CheckedOutRepository(context);

            var result = await repository.RemoveTagAsync(101, 7);

            Assert.IsFalse(result);
        }

        [TestMethod]
        public async Task RemoveTagAsync_TagOnCheckout_RemovesOnlyThatTag()
        {
            using var context = InMemoryDbContextFactory.Create();
            CatalogTestData.SeedPrintings(context, (101, 10));
            var staples = new CheckoutTag { Name = "Staples" };
            var snakeEye = new CheckoutTag { Name = "Snake-Eye" };
            context.CheckedOutCards.Add(new CheckedOutCard
            {
                CatalogPrintingID = 101,
                Tags = [new CheckedOutCardTag { CheckoutTag = staples }, new CheckedOutCardTag { CheckoutTag = snakeEye }]
            });
            await context.SaveChangesAsync();
            var repository = new CheckedOutRepository(context);

            var result = await repository.RemoveTagAsync(101, staples.ID);

            Assert.IsTrue(result);
            Assert.AreEqual(snakeEye.ID, (await context.CheckedOutCardTags.SingleAsync()).CheckoutTagID);
            Assert.AreEqual(2, await context.CheckoutTags.CountAsync());
        }

        [TestMethod]
        public async Task SetTagsAsync_EmptySet_LeavesCheckoutUntagged()
        {
            using var context = InMemoryDbContextFactory.Create();
            CatalogTestData.SeedPrintings(context, (101, 10));
            var staples = new CheckoutTag { Name = "Staples" };
            context.CheckedOutCards.Add(new CheckedOutCard { CatalogPrintingID = 101, Tags = [new CheckedOutCardTag { CheckoutTag = staples }] });
            await context.SaveChangesAsync();
            var repository = new CheckedOutRepository(context);

            var result = await repository.SetTagsAsync(101, []);

            Assert.IsTrue(result);
            Assert.AreEqual(0, await context.CheckedOutCardTags.CountAsync());
        }

        [TestMethod]
        public async Task SetTagsAsync_NewSet_ReplacesTagsAndIgnoresUnknownIDs()
        {
            using var context = InMemoryDbContextFactory.Create();
            CatalogTestData.SeedPrintings(context, (101, 10));
            var staples = new CheckoutTag { Name = "Staples" };
            var snakeEye = new CheckoutTag { Name = "Snake-Eye" };
            var branded = new CheckoutTag { Name = "Branded" };
            context.CheckoutTags.AddRange(snakeEye, branded);
            context.CheckedOutCards.Add(new CheckedOutCard
            {
                CatalogPrintingID = 101,
                Tags = [new CheckedOutCardTag { CheckoutTag = staples }, new CheckedOutCardTag { CheckoutTag = snakeEye }]
            });
            await context.SaveChangesAsync();
            var repository = new CheckedOutRepository(context);

            var result = await repository.SetTagsAsync(101, [snakeEye.ID, branded.ID, 999]);

            Assert.IsTrue(result);
            var tagIDs = await context.CheckedOutCardTags.Select(t => t.CheckoutTagID).OrderBy(id => id).ToListAsync();
            CollectionAssert.AreEqual(new[] { snakeEye.ID, branded.ID }.Order().ToArray(), tagIDs.ToArray());
        }

        [TestMethod]
        public async Task SetTagsAsync_NotCheckedOut_ReturnsFalse()
        {
            using var context = InMemoryDbContextFactory.Create();
            var repository = new CheckedOutRepository(context);

            var result = await repository.SetTagsAsync(101, [1]);

            Assert.IsFalse(result);
        }

        [TestMethod]
        public async Task UpdateAsync_ExistingRecord_UpdatesQuantity()
        {
            using var context = InMemoryDbContextFactory.Create();
            CatalogTestData.SeedPrintings(context, (101, 10));
            var repository = new CheckedOutRepository(context);
            await repository.AddAsync(new CheckedOutCard { CatalogPrintingID = 101, Quantity = 1 });

            await repository.UpdateAsync(101, 5);

            var result = await repository.GetAsync(101);
            Assert.AreEqual(5, result!.Quantity);
        }

        [TestMethod]
        public async Task UpdateAsync_NoSuchRecord_DoesNotThrow()
        {
            using var context = InMemoryDbContextFactory.Create();
            var repository = new CheckedOutRepository(context);

            await repository.UpdateAsync(999, 1);
        }
    }
}
