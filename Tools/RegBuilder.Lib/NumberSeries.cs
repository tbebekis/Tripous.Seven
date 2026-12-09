using System.Text.RegularExpressions;
using Tripous.Data;

namespace RegBuilder.Lib;

/// <summary>
/// Holds a code provider name and its Seven numbering pattern.
/// </summary>
internal sealed class NumberSeries
{
    static readonly Regex UnbracedTokens = new(
        @"(?<![A-Za-z0-9_{])(?:YYYY|YY|MM|DD|WW|Q|S|X+)(?![A-Za-z0-9_}])");

    /// <summary>
    /// Stores the validated name and pattern used by the schema and descriptor generators.
    /// </summary>
    NumberSeries(string Name, string Pattern)
    {
        if (Name.Length > 40 || Pattern.Length > 64)
        {
            throw new FormatException($"Code provider '{Name}' exceeds the number series name or pattern length.");
        }

        this.Name = Name;
        this.Pattern = Pattern;
    }

    /// <summary>
    /// Resolves Code metadata and adds the normal and optional draft series.
    /// </summary>
    internal static void Add(List<NumberSeries> Series, string DefaultName, string Options)
    {
        string[] Parts = Options.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        bool IsDraft = Parts.Length > 0 && string.Equals(Parts[0], "Draft", StringComparison.OrdinalIgnoreCase);
        int PatternIndex = IsDraft ? 1 : 0;
        int NameIndex = PatternIndex + 1;
        if (Parts.Length > NameIndex + 1)
        {
            throw new FormatException($"Invalid Code metadata for '{DefaultName}'.");
        }

        string Name = Parts.Length > NameIndex ? Parts[NameIndex] : DefaultName;
        string Pattern = Parts.Length > PatternIndex ? Parts[PatternIndex] : "{XXXXXX}";
        Pattern = UnbracedTokens.Replace(Pattern, Match => "{" + Match.Value + "}");
        try
        {
            _ = new CodeProviderEntry(Pattern, ResetPeriod.None);
        }
        catch (ArgumentException Error)
        {
            throw new FormatException($"Invalid Code pattern for '{Name}': {Error.Message}", Error);
        }

        Series.Add(new NumberSeries(Name, Pattern));
        if (IsDraft)
        {
            Series.Add(new NumberSeries("DRAFT-" + Name, "DRAFT-" + Pattern));
        }
    }

    /// <summary>
    /// Collects unique series from the application tables and detects conflicting patterns.
    /// </summary>
    internal static IReadOnlyDictionary<string, string> Collect(IReadOnlyList<SchemaTable> Tables)
    {
        Dictionary<string, string> Patterns = new(StringComparer.OrdinalIgnoreCase);
        foreach (NumberSeries Series in Tables.Where(Table => !Table.IsReference).SelectMany(Table => Table.NumberSeries))
        {
            if (Patterns.TryGetValue(Series.Name, out string Pattern) && Pattern != Series.Pattern)
            {
                throw new FormatException($"Code provider '{Series.Name}' declares conflicting patterns.");
            }

            Patterns[Series.Name] = Series.Pattern;
        }

        return Patterns;
    }

    /// <summary>The code that identifies this series.</summary>
    internal string Name { get; }

    /// <summary>The pattern in Seven's token format.</summary>
    internal string Pattern { get; }
}
