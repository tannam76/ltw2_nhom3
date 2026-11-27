using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CourseManagement.Services;

public static partial class SlugHelper
{
    public static string GenerateSlug(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Guid.NewGuid().ToString("n")[..8];

        var normalized = text.Trim()
            .Replace('đ', 'd')
            .Replace('Đ', 'D')
            .Normalize(NormalizationForm.FormD);

        var sb = new StringBuilder();
        foreach (var ch in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(ch);
            }
        }

        var clean = sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        clean = NonAlphaNumericRegex().Replace(clean, "-");
        clean = MultipleHyphensRegex().Replace(clean, "-").Trim('-');
        return string.IsNullOrEmpty(clean) ? Guid.NewGuid().ToString("n")[..8] : clean;
    }

    [GeneratedRegex("[^a-z0-9\\s-]")]
    private static partial Regex NonAlphaNumericRegex();

    [GeneratedRegex("-+")]
    private static partial Regex MultipleHyphensRegex();
}
