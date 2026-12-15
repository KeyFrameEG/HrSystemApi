using Helper.Text;

namespace Tests
{
    public sealed class SearchTextTests
    {
        [Theory]
        [InlineData("احمد", "أحمد")]
        [InlineData("مني", "منى")]
        [InlineData("فاطمه", "فاطمة")]
        [InlineData("اسلام", "إسلام")]
        [InlineData("امال", "آمال")]
        [InlineData("مُحَمَّد", "محمد")]
        [InlineData("SARA  Ali", "sara ali")]
        public void Both_spellings_normalize_alike(string typed, string stored) =>
            Assert.Equal(SearchText.Normalize(stored), SearchText.Normalize(typed));

        [Fact]
        public void The_stored_value_holds_both_names_and_a_typed_part_is_found_in_it() =>
            Assert.Contains(SearchText.Normalize("فاطمه"), SearchText.ForNames("فاطمة الزهراء", "Fatma Elzahraa"));

        [Theory]
        [InlineData(null)]
        [InlineData("   ")]
        public void Blank_gives_empty(string? text) => Assert.Equal(string.Empty, SearchText.Normalize(text));
    }
}
