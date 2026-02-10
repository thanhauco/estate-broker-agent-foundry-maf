using System.Globalization;
using System.Text.RegularExpressions;

namespace Orchestrator;

public static class QueryParser
{
    private static readonly Regex BedroomsRegex = new(
        @"\b(?<n>\d{1,2})\s*(?:-\s*)?(?:bed(?:room)?s?|br)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    private static readonly Regex BathroomsRegex = new(
        @"\b(?<n>\d{1,2})\s*(?:-\s*)?(?:bath(?:room)?s?|ba)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    private static readonly Regex BudgetRegex = new(
        @"\b(?:under|below|max|<=)\s*\$?\s*(?<n>[0-9][0-9,]*(?:\.[0-9]+)?)\s*(?<suf>[kKmM])?\b|\b\$\s*(?<n2>[0-9][0-9,]*(?:\.[0-9]+)?)\s*(?<suf2>[kKmM])\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    private static readonly Regex LocationRegex = new(
        @"\b(?:in|near)\s+(?<loc>[A-Za-z][A-Za-z .'-]{1,60})\b\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    public static ParsedQuery Parse(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return new ParsedQuery(null, null, null, null, null);
        }

        var bedrooms = TryInt(BedroomsRegex, query);
        var bathrooms = TryInt(BathroomsRegex, query);
        var maxBudget = TryBudget(query);
        var propertyType = TryPropertyType(query);
        var location = TryLocation(query);

        return new ParsedQuery(location, maxBudget, bedrooms, bathrooms, propertyType);
    }

    private static int? TryInt(Regex regex, string input)
    {
        var m = regex.Match(input);
        if (!m.Success)
        {
            return null;
        }

        return int.TryParse(m.Groups["n"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)
            ? n
            : null;
    }

    private static decimal? TryBudget(string input)
    {
        var m = BudgetRegex.Match(input);
        if (!m.Success)
        {
            return null;
        }

        var raw = m.Groups["n"].Success ? m.Groups["n"].Value : m.Groups["n2"].Value;
        var suffix = m.Groups["suf"].Success ? m.Groups["suf"].Value : m.Groups["suf2"].Value;

        raw = raw.Replace(",", string.Empty);
        if (!decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(suffix))
        {
            if (suffix.Equals("k", StringComparison.OrdinalIgnoreCase))
            {
                value *= 1_000m;
            }
            else if (suffix.Equals("m", StringComparison.OrdinalIgnoreCase))
            {
                value *= 1_000_000m;
            }
        }

        return value;
    }

    private static string? TryPropertyType(string input)
    {
        var q = input.ToLowerInvariant();
        if (q.Contains("condo") || q.Contains("condominium")) return "Condo";
        if (q.Contains("townhouse") || q.Contains("townhome")) return "Townhouse";
        if (q.Contains("single family") || q.Contains("sfh")) return "Single Family";
        if (q.Contains("duplex")) return "Duplex";
        return null;
    }

    private static string? TryLocation(string input)
    {
        var m = LocationRegex.Match(input.Trim());
        if (!m.Success)
        {
            return null;
        }

        var loc = m.Groups["loc"].Value.Trim();
        return string.IsNullOrWhiteSpace(loc) ? null : loc;
    }
}

public sealed record ParsedQuery(string? Location, decimal? MaxBudget, int? Bedrooms, int? Bathrooms, string? PropertyType);
