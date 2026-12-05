namespace CardCollector.Rules
{
    /// <summary>Pure normalization and validation rules for checkout tag names.</summary>
    public static class CheckoutTagRules
    {
        public const int MAX_NAME_LENGTH = 50;

        /// <summary>Returns the name trimmed, or an empty string for null.</summary>
        public static string NormalizeName(string? name) => name?.Trim() ?? string.Empty;

        /// <summary>Validates an already-normalized name; duplicates are checked against the database by the caller.</summary>
        public static IReadOnlyList<string> ValidateName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return ["Tag name is required."];

            if (name.Length > MAX_NAME_LENGTH)
                return [$"Tag name must be {MAX_NAME_LENGTH} characters or fewer."];

            return [];
        }
    }
}
