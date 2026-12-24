using System.Globalization;
using System.Text.RegularExpressions;

namespace JayMatajiGroups.Services
{
    public static class PriceParser
    {
        private static readonly Regex AmountPattern = new(
            @"^\s*(?:₹\s*|Rs\.?\s*|INR\s*)?([+-]?(?:\d+(?:\.\d*)?|\.\d+))\s*(Lakh(?:s)?|L|Crore|Cr|K)?\s*$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        public static decimal? Parse(string? text, string fieldName, ICollection<string> warnings, decimal maximum = decimal.MaxValue)
        {
            if (TryParse(text, out var amount) && (!amount.HasValue || amount.Value >= 0 && amount.Value <= maximum))
                return amount;
            warnings.Add(fieldName);
            return null;
        }

        public static string? WarningMessage(IReadOnlyCollection<string> fields) => fields.Count == 0
            ? null
            : $"Could not convert {string.Join(", ", fields)} to numeric values. The text was saved; numeric matching will ignore these values.";

        public static bool TryParse(string? text, out decimal? amount)
        {
            amount = null;
            if (string.IsNullOrWhiteSpace(text)) return true;

            var normalized = text.Replace(",", string.Empty).Trim();
            var match = AmountPattern.Match(normalized);
            if (!match.Success || !decimal.TryParse(match.Groups[1].Value, NumberStyles.Number,
                    CultureInfo.InvariantCulture, out var value))
                return false;

            var multiplier = match.Groups[2].Value.ToLowerInvariant() switch
            {
                "l" or "lakh" or "lakhs" => 100_000m,
                "cr" or "crore" => 10_000_000m,
                "k" => 1_000m,
                _ => 1m
            };

            try
            {
                amount = checked(value * multiplier);
                return true;
            }
            catch (OverflowException)
            {
                return false;
            }
        }
    }
}
