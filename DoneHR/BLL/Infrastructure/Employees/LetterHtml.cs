using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using DAL.Entities.Employees;

namespace BLL.Infrastructure.Employees
{
    /// <summary>The company's part of a letter: its name, print header and footer in the letter's language, and its logo as a data URI.</summary>
    public sealed record LetterCompany(string? Name, string? Header, string? Footer, string? LogoDataUri);

    /// <summary>
    /// A template body is HTML written by HR and shown in the browser of whoever previews a letter, so only
    /// text formatting passes (an allow-list of tags and attributes): no script, link, image, frame, form,
    /// comment, or style that loads anything. Values are HTML-encoded when they fill the placeholders, and a
    /// missing value is marked in the letter and listed.
    /// </summary>
    public static partial class LetterHtml
    {
        private static readonly HashSet<string> Tags = new(StringComparer.OrdinalIgnoreCase)
        {
            "p", "br", "b", "strong", "i", "em", "u", "h1", "h2", "h3", "h4", "ul", "ol", "li",
            "table", "thead", "tbody", "tr", "th", "td", "div", "span", "hr",
        };

        private static readonly HashSet<string> Attributes = new(StringComparer.OrdinalIgnoreCase) { "class", "style", "dir", "align", "colspan", "rowspan" };

        private static readonly string[] UnsafeValueParts = ["javascript:", "url(", "expression", "@import", "\\", "<", ">"];

        [GeneratedRegex(@"<\s*/?\s*([a-zA-Z0-9]+)([^<>]*)>")]
        private static partial Regex Tag();

        [GeneratedRegex(@"([a-zA-Z_][-a-zA-Z0-9_]*)\s*=\s*(""[^""]*""|'[^']*')|([a-zA-Z_][-a-zA-Z0-9_]*)")]
        private static partial Regex Attribute();

        public static bool IsAllowed(string body)
        {
            if (Tag().Replace(body, string.Empty).Contains('<'))
                return false;
            return Tag().Matches(body).All(tag => Tags.Contains(tag.Groups[1].Value) && AttributesAllowed(tag.Groups[2].Value));
        }

        /// <summary>Every attribute is one of the list, quoted, with a value that loads and runs nothing; nothing else is left in the tag.</summary>
        private static bool AttributesAllowed(string text)
        {
            var attributes = text.Trim().TrimEnd('/');
            if (Attribute().Replace(attributes, string.Empty).Trim().Length > 0)
                return false;
            foreach (Match attribute in Attribute().Matches(attributes))
            {
                var name = attribute.Groups[1].Success ? attribute.Groups[1].Value : attribute.Groups[3].Value;
                var value = WebUtility.HtmlDecode(attribute.Groups[2].Value).ToLowerInvariant();
                if (!Attributes.Contains(name) || UnsafeValueParts.Any(value.Contains))
                    return false;
            }
            return true;
        }

        /// <summary>The body with every placeholder filled, and the keys of the values that are missing, in their order.</summary>
        public static (string Html, List<string> Missing) Fill(string body, IReadOnlyDictionary<string, string?> values, Func<string, string> labelOf)
        {
            var missing = new List<string>();
            var html = LetterPlaceholders.Replace(body, key =>
            {
                if (values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
                    return Text(value);
                if (!missing.Contains(key))
                    missing.Add(key);
                return $"<span class=\"hr-letter-missing\">[{Text(labelOf(key))}]</span>";
            });
            return (html, missing);
        }

        /// <summary>The letter: the company's logo, name, and header, the body, then the footer; right to left for Arabic.</summary>
        public static string Wrap(string language, LetterCompany company, string body)
        {
            var html = new StringBuilder();
            html.Append($"<div class=\"hr-letter\" dir=\"{Direction(language)}\" lang=\"{language}\"><header class=\"hr-letter-header\">");
            if (company.LogoDataUri != null)
                html.Append($"<img class=\"hr-letter-logo\" src=\"{company.LogoDataUri}\" alt=\"\">");
            html.Append($"<div class=\"hr-letter-company\">{Text(company.Name)}</div>");
            if (!string.IsNullOrWhiteSpace(company.Header))
                html.Append($"<div class=\"hr-letter-header-text\">{Text(company.Header)}</div>");
            html.Append($"</header><main class=\"hr-letter-body\">{body}</main>");
            if (!string.IsNullOrWhiteSpace(company.Footer))
                html.Append($"<footer class=\"hr-letter-footer\">{Text(company.Footer)}</footer>");
            return html.Append("</div>").ToString();
        }

        public static string Direction(string language) => language == LetterLanguages.Arabic ? "rtl" : "ltr";

        private static string Text(string? value) =>
            WebUtility.HtmlEncode(value ?? string.Empty).Replace("\r\n", "<br>").Replace("\n", "<br>");
    }
}
