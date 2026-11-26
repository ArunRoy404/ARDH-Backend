using System.Collections.Generic;
using System.IO.Compression;
using CleanArchitecture.Domain.Constants;

namespace CleanArchitecture.Application.Common.Utilities;

public static class BulkAttachmentZip
{
    public static IEnumerable<(string FileName, ZipArchiveEntry Entry)> GetFiles(ZipArchive archive)
    {
        foreach (var entry in archive.Entries)
        {
            var pathParts = entry.FullName.Split('/', '\\');
            if (BulkAttachmentLimits.IsJunkEntry(pathParts, entry.ExternalAttributes))
            {
                continue;
            }

            yield return (pathParts[^1], entry);
        }
    }
}
