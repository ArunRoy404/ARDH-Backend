using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace CleanArchitecture.Application.Common.Utilities;

public static class UploadFileStorage
{
    public static async Task<string> SaveAsync(
        AppSettings appSettings,
        string contentRootPath,
        string extension,
        string folderName,
        Func<Stream, CancellationToken, Task> copyAsync,
        CancellationToken cancellationToken = default)
    {
        var fileName = $"{Guid.NewGuid()}{extension}";
        var cleanFolder = folderName.Trim('/');
        var storagePath = Path.Combine(contentRootPath, cleanFolder);
        Directory.CreateDirectory(storagePath);

        var filePath = Path.Combine(storagePath, fileName);
        var stream = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write);
        try
        {
            using (stream)
            {
                await copyAsync(stream, cancellationToken);
            }
        }
        catch
        {
            File.Delete(filePath);
            throw;
        }

        var baseUrl = !string.IsNullOrWhiteSpace(appSettings.BaseURL)
            ? appSettings.BaseURL.TrimEnd('/')
            : appSettings.AppUrl?.TrimEnd('/') ?? string.Empty;

        return $"{baseUrl}/{cleanFolder}/{fileName}";
    }
}
