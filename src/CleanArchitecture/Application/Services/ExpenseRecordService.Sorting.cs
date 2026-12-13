using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Domain.Entities;

namespace CleanArchitecture.Application.Services;

public partial class ExpenseRecordService
{
    private async Task<IEnumerable<ExpenseRecord>> SortRows(IEnumerable<ExpenseRecord> source, string? sortBy, string? sortDir, bool reportSort = false)
    {
        var names = new Dictionary<Guid, string?>();
        var keys = new Dictionary<string, Func<ExpenseRecord, object?>>
        {
            ["category"] = x => x.Category.ToString(),
            ["summary"] = x => SummaryText(x.Description, x.SpecificItem),
            ["amount"] = x => x.Amount,
            ["building"] = x => x.BuildingId.HasValue ? names.GetValueOrDefault(x.BuildingId.Value) : null,
            ["vendor"] = x => x.VendorId.HasValue ? names.GetValueOrDefault(x.VendorId.Value) : null,
            ["date"] = x => x.ExpenseDate,
            ["status"] = x => x.Status.ToString()
        };
        if (reportSort)
        {
            keys.Remove("summary");
            keys["description"] = x => SummaryText(x.Description, x.SpecificItem);
        }
        ListSorting.Validate(sortBy, sortDir, keys.Keys);
        if (sortBy == null) return source.OrderByDescending(x => x.ExpenseDate);
        var rows = source.ToList();
        if (ListSorting.IsKey(sortBy, "building"))
        {
            var ids = rows.Where(x => x.BuildingId.HasValue).Select(x => x.BuildingId!.Value).Distinct().ToList();
            var related = await _unitOfWork.BuildingRepository.GetAllAsync(x => ids.Contains(x.Id));
            names = related.ToDictionary(x => x.Id, x => (string?)x.BuildingName);
        }
        if (ListSorting.IsKey(sortBy, "vendor"))
        {
            var ids = rows.Where(x => x.VendorId.HasValue).Select(x => x.VendorId!.Value).Distinct().ToList();
            var related = await _unitOfWork.VendorRepository.GetAllAsync(x => ids.Contains(x.Id));
            names = related.ToDictionary(x => x.Id, x => (string?)(string.IsNullOrEmpty(x.CompanyName) ? x.Name : x.CompanyName));
        }
        return ListSorting.Apply(rows, sortBy, sortDir, keys, rows => rows.OrderByDescending(x => x.ExpenseDate), x => x.Id,
            Array.Empty<string>(), (x => x.ExpenseDate, true));
    }

    // The table preview uses description, falling back to specific item, as decoded plain text.
    private static string SummaryText(string? description, string? specificItem)
    {
        var html = string.IsNullOrEmpty(description) ? specificItem ?? "" : description;
        var text = System.Text.RegularExpressions.Regex.Replace(html,
            @"<!--.*?-->|</?[A-Za-z](?:[^>""']|""[^""]*""|'[^']*')*>|<![^>]*>", "",
            System.Text.RegularExpressions.RegexOptions.Singleline);
        return System.Text.RegularExpressions.Regex.Replace(System.Net.WebUtility.HtmlDecode(text), @"\s+", " ").Trim();
    }
}

