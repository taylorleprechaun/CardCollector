using Microsoft.EntityFrameworkCore;

namespace CardCollector.Data
{
    /// <summary>
    /// Idempotent DDL run at startup after <c>EnsureCreated()</c>, which only builds a brand-new database.
    /// Each statement must match what EF generates for a fresh database, so an existing database ends up
    /// with the same schema.
    /// </summary>
    public static class StartupSchemaPatches
    {
        private static readonly string[] _statements =
        [
            """
            CREATE TABLE IF NOT EXISTS "CheckoutTags" (
                "ID" INTEGER NOT NULL CONSTRAINT "PK_CheckoutTags" PRIMARY KEY AUTOINCREMENT,
                "DateCreated" TEXT NOT NULL,
                "DateModified" TEXT NOT NULL,
                "Name" TEXT COLLATE NOCASE NOT NULL
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "CheckedOutCardTags" (
                "CheckedOutCardID" INTEGER NOT NULL,
                "CheckoutTagID" INTEGER NOT NULL,
                "DateCreated" TEXT NOT NULL,
                CONSTRAINT "PK_CheckedOutCardTags" PRIMARY KEY ("CheckedOutCardID", "CheckoutTagID"),
                CONSTRAINT "FK_CheckedOutCardTags_CheckedOutCards_CheckedOutCardID" FOREIGN KEY ("CheckedOutCardID") REFERENCES "CheckedOutCards" ("ID") ON DELETE CASCADE,
                CONSTRAINT "FK_CheckedOutCardTags_CheckoutTags_CheckoutTagID" FOREIGN KEY ("CheckoutTagID") REFERENCES "CheckoutTags" ("ID") ON DELETE CASCADE
            );
            """,
            """CREATE INDEX IF NOT EXISTS "IX_CheckedOutCardTags_CheckoutTagID" ON "CheckedOutCardTags" ("CheckoutTagID");""",
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_CheckoutTags_Name" ON "CheckoutTags" ("Name");"""
        ];

        /// <summary>Applies every patch; safe to run on every start.</summary>
        public static void Apply(AppDBContext context)
        {
            if (context is null) throw new ArgumentNullException(nameof(context));

            foreach (var statement in _statements)
                context.Database.ExecuteSqlRaw(statement);
        }
    }
}
