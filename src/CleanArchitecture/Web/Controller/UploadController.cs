using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using CleanArchitecture.Application;
using CleanArchitecture.Application.Common;
using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Domain.Constants;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;

namespace CleanArchitecture.Web.Controller;

[Authorize] 
[ApiController]
[Route("api/upload")]
public class UploadController(AppSettings appSettings, IWebHostEnvironment environment) : BaseController
{
    // BulkAttachmentLimits exposes a predicate and keeps the underlying collections private.
    private static readonly string[] AttachmentZipExtensions = typeof(BulkAttachmentLimits)
        .GetFields(BindingFlags.NonPublic | BindingFlags.Static)
        .Select(field => field.GetValue(null))
        .OfType<IEnumerable<string>>()
        .SelectMany(extensions => extensions)
        .Where(BulkAttachmentLimits.IsAllowedExtension)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .OrderBy(extension => extension, StringComparer.Ordinal)
        .ToArray();

    private readonly AppSettings _appSettings = appSettings;
    private readonly IWebHostEnvironment _environment = environment;

    /// <summary>
    /// [F-01] Upload image file (PNG, JPG, WEBP)
    /// </summary>
    [HttpPost("image")]
    [SwaggerOperation(Summary = "[F-01] Upload image file (PNG, JPG, WEBP)")]
    [SwaggerResponse(200, "Image uploaded successfully.")]
    [SwaggerResponse(400, "Invalid image format or size.")]
    public async Task<IActionResult> UploadImage(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "No file uploaded." });
        }

        var allowedExtensions = new[] { ".png", ".jpg", ".jpeg", ".webp" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(extension))
        {
            return BadRequest(new { message = $"Invalid image format. Allowed formats: {string.Join(", ", allowedExtensions)}" });
        }

        var url = await SaveFileAsync(file, extension, _appSettings.FileStorageSettings.ImagePath ?? "image");
        return Ok(new { url });
    }

    /// <summary>
    /// [F-02] Upload document file (PDF, DOC, etc.)
    /// </summary>
    [HttpPost("document")]
    [SwaggerOperation(Summary = "[F-02] Upload document file (PDF, DOC, etc.)")]
    [SwaggerResponse(200, "Document uploaded successfully.")]
    [SwaggerResponse(400, "Invalid document format.")]
    public async Task<IActionResult> UploadDocument(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "No file uploaded." });
        }

        var allowedExtensions = new[] { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".txt", ".csv" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(extension))
        {
            return BadRequest(new { message = $"Invalid document format. Allowed formats: {string.Join(", ", allowedExtensions)}" });
        }

        var url = await SaveFileAsync(file, extension, _appSettings.FileStorageSettings.DocumentPath ?? "document");
        return Ok(new { url });
    }

    /// <summary>
    /// [F-05] Upload XLSX file (for bulk uploads)
    /// </summary>
    [HttpPost("xlsx")]
    [SwaggerOperation(Summary = "[F-05] Upload XLSX file (for bulk uploads)")]
    [SwaggerResponse(200, "XLSX file uploaded successfully.")]
    [SwaggerResponse(400, "Invalid XLSX format or size.")]
    public async Task<IActionResult> UploadXlsx(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "No file uploaded." });
        }

        var allowedExtensions = new[] { ".xlsx" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(extension))
        {
            return BadRequest(new { message = "Invalid file format. Only .xlsx files are allowed." });
        }

        var url = await SaveFileAsync(file, extension, _appSettings.FileStorageSettings.BulkUploadPath ?? "bulk-upload");
        return Ok(new { url });
    }

    /// <summary>
    /// [F-06] Upload a ZIP file containing attachments for a bulk upload.
    /// </summary>
    [HttpPost("attachments-zip")]
    [RequestSizeLimit(BulkAttachmentLimits.RequestSizeLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = BulkAttachmentLimits.RequestSizeLimit)]
    [SwaggerOperation(Summary = "[F-06] Upload attachments ZIP for a bulk upload")]
    [SwaggerResponse(200, "Attachments ZIP uploaded successfully.")]
    [SwaggerResponse(400, "Invalid attachments ZIP.")]
    public async Task<IActionResult> UploadAttachmentsZip(
        IFormFile? file, [FromServices] IUnitOfWork unitOfWork, CancellationToken cancellationToken)
    {
        if (file == null)
        {
            return AttachmentZipError("No file uploaded.");
        }

        if (!string.Equals(Path.GetExtension(file.FileName), ".zip", StringComparison.OrdinalIgnoreCase))
        {
            return AttachmentZipError("Invalid file format. Only .zip files are allowed.");
        }

        var (maxZipSizeMb, maxFileSizeMb, maxFiles) = await ReadAttachmentZipLimitsAsync(unitOfWork);
        if (file.Length > maxZipSizeMb * BulkAttachmentLimits.BytesPerMb)
        {
            return AttachmentZipError($"The attachments zip must be {maxZipSizeMb} MB or smaller.");
        }

        var (fileCount, error) = ValidateAttachmentZip(file, maxFiles, maxFileSizeMb);
        if (error != null)
        {
            return AttachmentZipError(error);
        }

        var url = await SaveFileAsync(file, ".zip", _appSettings.FileStorageSettings.BulkUploadPath ?? "bulk-upload", cancellationToken);
        return new JsonResult(new { url, fileCount });
    }

    /// <summary>
    /// [F-07] Get the current limits and allowed file extensions for attachments ZIP uploads.
    /// </summary>
    [HttpGet("attachments-zip/limits")]
    [SwaggerOperation(Summary = "[F-07] Get attachments ZIP upload limits")]
    [SwaggerResponse(200, "Attachments ZIP limits retrieved successfully.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(403, "File upload permission required.")]
    public async Task<IActionResult> GetAttachmentZipLimits([FromServices] IUnitOfWork unitOfWork)
    {
        // The shared permission filter blocks viewer uploads on write requests.
        var role = User.Claims.FirstOrDefault(claim => claim.Type == ClaimTypes.Role || claim.Type == "role")?.Value;
        if (User.IsInRole("viewer") || string.Equals(role, "viewer", StringComparison.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        var (maxZipSizeMb, maxFileSizeMb, maxFiles) = await ReadAttachmentZipLimitsAsync(unitOfWork);
        return new JsonResult(new { maxZipSizeMb, maxFileSizeMb, maxFiles, allowedExtensions = AttachmentZipExtensions });
    }

    private static async Task<(int MaxZipSizeMb, int MaxFileSizeMb, int MaxFiles)> ReadAttachmentZipLimitsAsync(IUnitOfWork unitOfWork)
    {
        var setting = await unitOfWork.SettingRepository.FirstOrDefaultAsync(x => true);
        return (
            setting?.BulkZipMaxSizeMb ?? BulkAttachmentLimits.DefaultZipSizeMb,
            setting?.BulkZipMaxFileSizeMb ?? BulkAttachmentLimits.DefaultFileSizeMb,
            setting?.BulkZipMaxFiles ?? BulkAttachmentLimits.DefaultFiles);
    }

    private static (int FileCount, string? Error) ValidateAttachmentZip(IFormFile file, int maxFiles, int maxFileSizeMb)
    {
        try
        {
            using var stream = file.OpenReadStream();
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            var files = BulkAttachmentZip.GetFiles(archive).Take(maxFiles + 1).ToArray();
            if (files.Length > maxFiles)
            {
                return (0, $"The attachments zip may contain at most {maxFiles} files.");
            }

            var invalidTypes = files
                .Where(file => !BulkAttachmentLimits.IsAllowedExtension(Path.GetExtension(file.FileName)))
                .Select(file => file.FileName)
                .Take(10).ToArray();
            if (invalidTypes.Length > 0)
            {
                return (0, $"The attachments zip contains unsupported file types: {string.Join(", ", invalidTypes)}.");
            }

            var oversized = files
                .Where(file => file.Entry.Length > maxFileSizeMb * BulkAttachmentLimits.BytesPerMb)
                .Select(file => file.FileName)
                .Take(10).ToArray();
            if (oversized.Length > 0)
            {
                return (0, $"These attachments exceed the {maxFileSizeMb} MB per-file limit: {string.Join(", ", oversized)}.");
            }

            var duplicates = files
                .GroupBy(file => file.FileName, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .Take(10).ToArray();
            if (duplicates.Length > 0)
            {
                return (0, $"The attachments zip contains duplicate file names: {string.Join(", ", duplicates)}.");
            }

            return (files.Length, null);
        }
        catch (InvalidDataException)
        {
            return (0, "The uploaded file could not be opened as a zip archive.");
        }
    }

    private static JsonResult AttachmentZipError(string message) =>
        new(new { message }) { StatusCode = StatusCodes.Status400BadRequest };

    /// <summary>
    /// [F-03] Upload tenant ID proof document (PDF, DOC, etc.)
    /// </summary>
    [HttpPost("id-proof")]
    [SwaggerOperation(Summary = "[F-03] Upload tenant ID proof document (PDF, DOC, etc.)")]
    [SwaggerResponse(200, "ID proof uploaded successfully.")]
    [SwaggerResponse(400, "Invalid document format.")]
    public async Task<IActionResult> UploadIdProof(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "No file uploaded." });
        }

        var allowedExtensions = new[] { ".pdf", ".doc", ".docx", ".jpg", ".jpeg", ".png" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(extension))
        {
            return BadRequest(new { message = $"Invalid document format. Allowed formats: {string.Join(", ", allowedExtensions)}" });
        }

        var url = await SaveFileAsync(file, extension, _appSettings.FileStorageSettings.DocumentPath ?? "document");
        return Ok(new { url });
    }

    /// <summary>
    /// [F-04] Delete uploaded file
    /// </summary>
    [HttpDelete("{fileId}")]
    [SwaggerOperation(Summary = "[F-04] Delete uploaded file")]
    [SwaggerResponse(200, "File deleted successfully.")]
    [SwaggerResponse(404, "File not found.")]
    public IActionResult DeleteFile(string fileId)
    {
        if (string.IsNullOrWhiteSpace(fileId))
        {
            return BadRequest(new { message = "Invalid file ID." });
        }

        var safeFileId = Path.GetFileName(fileId);
        if (string.IsNullOrWhiteSpace(safeFileId))
        {
            return BadRequest(new { message = "Invalid file ID." });
        }

        var folders = new[]
        {
            _appSettings.FileStorageSettings.ImagePath ?? "image",
            _appSettings.FileStorageSettings.DocumentPath ?? "document",
            _appSettings.FileStorageSettings.BulkUploadPath ?? "bulk-upload",
            _appSettings.FileStorageSettings.Path ?? "image"
        };

        var deleted = false;
        foreach (var folder in folders.Distinct())
        {
            var storagePath = Path.Combine(_environment.ContentRootPath, folder.Trim('/'));
            if (!Directory.Exists(storagePath))
            {
                continue;
            }

            var files = Directory.GetFiles(storagePath, $"{safeFileId}.*");
            if (files.Length > 0)
            {
                foreach (var filePath in files)
                {
                    System.IO.File.Delete(filePath);
                }
                deleted = true;
            }
            else
            {
                var exactFile = Path.Combine(storagePath, safeFileId);
                if (System.IO.File.Exists(exactFile))
                {
                    System.IO.File.Delete(exactFile);
                    deleted = true;
                }
            }
        }

        if (deleted)
        {
            return Ok(new { message = "File deleted successfully." });
        }

        return NotFound(new { message = "File not found." });
    }

    private Task<string> SaveFileAsync(IFormFile file, string extension, string folderName, CancellationToken cancellationToken = default) =>
        UploadFileStorage.SaveAsync(_appSettings, _environment.ContentRootPath, extension, folderName, file.CopyToAsync, cancellationToken);
}
