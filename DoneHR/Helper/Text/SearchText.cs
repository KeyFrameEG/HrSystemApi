using System.Text;

namespace Helper.Text
{
    /// <summary>
    /// The one normalizer for name search (plan section 5.3). The stored search column and the typed
    /// search both pass through it, so "احمد" finds "أحمد", "مني" finds "منى", and "فاطمه" finds "فاطمة".
    /// </summary>
    public static class SearchText
    {
        private const char Tatweel = 'ـ';

        /// <summary>
        /// Lower case; the alef forms (أ إ آ ٱ) become ا, ى becomes ي, ة becomes ه; diacritics and tatweel
        /// are dropped; runs of spaces become one. Null or blank gives an empty string.
        /// </summary>
        public static string Normalize(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            var builder = new StringBuilder(text.Length);
            foreach (var letter in text.Trim().ToLowerInvariant())
            {
                if (IsDiacritic(letter) || letter == Tatweel)
                    continue;
                if (char.IsWhiteSpace(letter))
                {
                    if (builder.Length > 0 && builder[^1] != ' ')
                        builder.Append(' ');
                    continue;
                }
                builder.Append(Fold(letter));
            }
            return builder.ToString();
        }

        /// <summary>The stored search value of a record with Arabic and English names.</summary>
        public static string ForNames(string? nameAr, string? nameEn) =>
            Normalize($"{nameAr} {nameEn}");

        private static char Fold(char letter) => letter switch
        {
            'أ' or 'إ' or 'آ' or 'ٱ' => 'ا',
            'ى' => 'ي',
            'ة' => 'ه',
            _ => letter,
        };

        /// <summary>The Arabic harakat, tanween, shadda, sukun, and the superscript alef.</summary>
        private static bool IsDiacritic(char letter) => letter is >= 'ً' and <= 'ْ' || letter == 'ٰ';
    }
}
