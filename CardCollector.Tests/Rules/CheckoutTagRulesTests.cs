using CardCollector.Rules;

namespace CardCollector.Tests.Rules
{
    [TestClass]
    public sealed class CheckoutTagRulesTests
    {
        [TestMethod]
        [DataRow(null, "", DisplayName = "Null name")]
        [DataRow("  Staples  ", "Staples", DisplayName = "Padded name")]
        public void NormalizeName_Input_ReturnsTrimmedName(string? name, string expected)
        {
            var result = CheckoutTagRules.NormalizeName(name);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void ValidateName_BlankName_ReturnsRequiredError()
        {
            var result = CheckoutTagRules.ValidateName(string.Empty);

            CollectionAssert.AreEqual(new[] { "Tag name is required." }, result.ToArray());
        }

        [TestMethod]
        public void ValidateName_NameAtMaxLength_ReturnsNoErrors()
        {
            var result = CheckoutTagRules.ValidateName(new string('a', CheckoutTagRules.MAX_NAME_LENGTH));

            Assert.AreEqual(0, result.Count);
        }

        [TestMethod]
        public void ValidateName_NameOverMaxLength_ReturnsLengthError()
        {
            var result = CheckoutTagRules.ValidateName(new string('a', CheckoutTagRules.MAX_NAME_LENGTH + 1));

            CollectionAssert.AreEqual(new[] { "Tag name must be 50 characters or fewer." }, result.ToArray());
        }
    }
}
