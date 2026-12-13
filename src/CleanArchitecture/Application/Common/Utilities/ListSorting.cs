using CleanArchitecture.Application.Common.Exceptions;

namespace CleanArchitecture.Application.Common.Utilities;

/// <summary>Explicit column sorting for materialized, filtered lists, before pagination.</summary>
public static class ListSorting
{
    public static void Validate(string? sortBy, string? sortDir, IEnumerable<string> allowed)
    {
        var keys = allowed.ToList();
        if (sortBy != null && !keys.Contains(sortBy, StringComparer.OrdinalIgnoreCase))
            throw ReportException.BadRequestException($"Cannot sort by '{sortBy}'. Allowed: {string.Join(", ", keys)}.");
        if (sortDir != null && !IsKey(sortDir, "asc") && !IsKey(sortDir, "desc"))
            throw ReportException.BadRequestException(
                $"Cannot sort by '{sortDir}'. Allowed: {string.Join(", ", keys)}. sortDir allowed: asc, desc.");
    }

    public static bool IsKey(string? input, string key) => string.Equals(input, key, StringComparison.OrdinalIgnoreCase);

    public static IEnumerable<T> Apply<T>(
        IEnumerable<T> rows, string? sortBy, string? sortDir,
        IReadOnlyDictionary<string, Func<T, object?>> keys,
        Func<IEnumerable<T>, IEnumerable<T>> defaultOrder, Func<T, Guid> id,
        IEnumerable<string>? naturalKeys = null,
        params (Func<T, object?> Key, bool Descending)[] defaultTies)
    {
        Validate(sortBy, sortDir, keys.Keys);
        // Do not add an Id tie-break or materialize/reorder the legacy path.
        if (sortBy == null) return defaultOrder(rows);

        var key = keys.Single(x => IsKey(sortBy, x.Key)).Value;
        bool natural = naturalKeys?.Contains(sortBy, StringComparer.OrdinalIgnoreCase) == true;
        var comparer = new ValueComparer(natural, IsKey(sortDir, "desc"));
        var ordered = rows.OrderBy(x => IsMissing(key(x))).ThenBy(key, comparer);
        foreach (var tie in defaultTies)
            ordered = tie.Descending ? ordered.ThenByDescending(tie.Key) : ordered.ThenBy(tie.Key);
        return ordered.ThenBy(id);
    }

    private static bool IsMissing(object? value) => value == null || value is string s && s.Length == 0;

    private sealed class ValueComparer(bool natural, bool descending) : IComparer<object?>
    {
        public int Compare(object? x, object? y)
        {
            // Missing values have their own ascending bucket in Apply, in either direction.
            if (IsMissing(x) && IsMissing(y)) return 0;
            int result = x is string a && y is string b
                ? natural ? CompareNatural(a, b) : StringComparer.OrdinalIgnoreCase.Compare(a, b)
                : Comparer<object?>.Default.Compare(x, y);
            return descending ? -Math.Sign(result) : result;
        }
    }

    private static int CompareNatural(string a, string b)
    {
        int i = 0, j = 0;
        while (i < a.Length && j < b.Length)
        {
            if (char.IsAsciiDigit(a[i]) && char.IsAsciiDigit(b[j]))
            {
                int startA = i, startB = j;
                while (i < a.Length && char.IsAsciiDigit(a[i])) i++;
                while (j < b.Length && char.IsAsciiDigit(b[j])) j++;
                while (startA < i && a[startA] == '0') startA++;
                while (startB < j && b[startB] == '0') startB++;
                int length = (i - startA).CompareTo(j - startB);
                if (length != 0) return length;
                int digits = a.AsSpan(startA, i - startA).SequenceCompareTo(b.AsSpan(startB, j - startB));
                if (digits != 0) return digits;
            }
            else
            {
                int chars = char.ToUpperInvariant(a[i]).CompareTo(char.ToUpperInvariant(b[j]));
                if (chars != 0) return chars;
                i++; j++;
            }
        }
        return (a.Length - i).CompareTo(b.Length - j);
    }
}
