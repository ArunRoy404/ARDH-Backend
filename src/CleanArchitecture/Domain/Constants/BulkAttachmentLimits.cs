using System;
using System.Collections.Generic;
using System.Linq;

namespace CleanArchitecture.Domain.Constants;

public static class BulkAttachmentLimits
{
    public const long BytesPerMb = 1024L * 1024;
    public const int MinZipSizeMb = 10;
    public const int MaxZipSizeMb = 500;
    public const int DefaultZipSizeMb = 100;
    public const long RequestSizeLimit = (MaxZipSizeMb + 20) * BytesPerMb;

    public const int MinFileSizeMb = 1;
    public const int MaxFileSizeMb = 100;
    public const int DefaultFileSizeMb = 10;

    public const int MinFiles = 1;
    public const int MaxFiles = 5000;
    public const int DefaultFiles = 1000;

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private static readonly HashSet<string> DocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx"
    };

    private static readonly HashSet<string> JunkFileNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ".DS_Store", "Thumbs.db", "desktop.ini"
    };

    public static bool IsImageExtension(string extension) => ImageExtensions.Contains(extension);

    public static bool IsAllowedExtension(string extension) =>
        IsImageExtension(extension) || DocumentExtensions.Contains(extension);

    public static bool IsJunkEntry(string[] pathParts) =>
        pathParts[^1].Length == 0 || JunkFileNames.Contains(pathParts[^1]) ||
        pathParts.SkipLast(1).Contains("__MACOSX", StringComparer.OrdinalIgnoreCase);
}
