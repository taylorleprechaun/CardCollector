using CardCollector.Data;
using CardCollector.Data.Models;
using CardCollector.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;

namespace CardCollector.Tests.Data
{
    [TestClass]
    public sealed class StartupSchemaPatchesTests
    {
        [TestMethod]
        public void Apply_FreshDatabase_IsANoOpAndCanRunTwice()
        {
            var (context, connection) = InMemoryDbContextFactory.CreateSqlite();
            using (connection)
            using (context)
            {
                StartupSchemaPatches.Apply(context);
                StartupSchemaPatches.Apply(context);

                Assert.AreEqual(0, context.CheckoutTags.Count());
            }
        }

        [TestMethod]
        public async Task Apply_DatabaseWithoutTagTables_CreatesThemWithUniqueNamesAndCascades()
        {
            var (context, connection) = InMemoryDbContextFactory.CreateSqlite();
            using (connection)
            using (context)
            {
                CatalogTestData.SeedSqlitePrintings(context, 101);
                context.Database.ExecuteSqlRaw("""DROP TABLE "CheckedOutCardTags";""");
                context.Database.ExecuteSqlRaw("""DROP TABLE "CheckoutTags";""");

                StartupSchemaPatches.Apply(context);

                var staples = new CheckoutTag { Name = "Staples" };
                context.CheckedOutCards.Add(new CheckedOutCard { CatalogPrintingID = 101, Tags = [new CheckedOutCardTag { CheckoutTag = staples }] });
                await context.SaveChangesAsync();
                context.ChangeTracker.Clear();

                context.CheckoutTags.Add(new CheckoutTag { Name = "STAPLES" });
                await Assert.ThrowsExactlyAsync<DbUpdateException>(() => context.SaveChangesAsync());
                context.ChangeTracker.Clear();

                // Deleting the checkout in SQL (bypassing EF) proves the database itself cascades to the links.
                await context.Database.ExecuteSqlRawAsync("""DELETE FROM "CheckedOutCards";""");
                Assert.AreEqual(0, await context.CheckedOutCardTags.CountAsync());
            }
        }

        [TestMethod]
        public void Apply_NullContext_ThrowsArgumentNullException()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => StartupSchemaPatches.Apply(null!));
        }
    }
}
