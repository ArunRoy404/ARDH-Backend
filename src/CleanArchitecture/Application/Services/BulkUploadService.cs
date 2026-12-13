using CleanArchitecture.Application.Common.ReferenceData;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.Application.Common;
using CleanArchitecture.Application.Common.Exceptions;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Domain.Constants;
using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Shared.Domain.Enums;
using CleanArchitecture.Shared.Models.Apartment;
using CleanArchitecture.Shared.Models.ApartmentChargeHistory;
using CleanArchitecture.Shared.Models.BulkUpload;
using CleanArchitecture.Shared.Models.Equipment;
using CleanArchitecture.Shared.Models.Expenses;
using CleanArchitecture.Shared.Models.Income;
using CleanArchitecture.Shared.Models.Maintenance;
using CleanArchitecture.Shared.Models.Owner;
using CleanArchitecture.Shared.Models.Tenant;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace CleanArchitecture.Application.Services;

public class BulkUploadService(
    IUnitOfWork unitOfWork,
    IBulkUploadQueue bulkUploadQueue,
    ICurrentUser currentUser,
    AppSettings appSettings,
    IWebHostEnvironment environment,
    IApartmentService apartmentService,
    ITenantService tenantService,
    IOwnerService ownerService,
    IIncomeRecordService incomeRecordService,
    IExpenseRecordService expenseRecordService,
    IMaintenanceRequestService maintenanceRequestService,
    IEquipmentService equipmentService,
    IBulkUploadProgressBroadcaster progressBroadcaster,
    IValidator<ApartmentCreateRequest> apartmentValidator,
    IValidator<ApartmentChargeRangeCreateRequest> chargeRangeValidator,
    IValidator<TenantCreateRequest> tenantValidator,
    IValidator<OwnerCreateRequest> ownerValidator,
    IValidator<IncomeRecordCreateRequest> incomeRecordValidator,
    IValidator<ExpenseRecordCreateRequest> expenseRecordValidator,
    IValidator<MaintenanceRequestCreateRequest> maintenanceRequestValidator,
    IValidator<EquipmentCreateRequest> equipmentValidator,
    ILogger<BulkUploadService> logger) : IBulkUploadService
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IBulkUploadQueue _bulkUploadQueue = bulkUploadQueue;
    private readonly ICurrentUser _currentUser = currentUser;
    private readonly AppSettings _appSettings = appSettings;
    private readonly IWebHostEnvironment _environment = environment;
    private readonly IApartmentService _apartmentService = apartmentService;
    private readonly ITenantService _tenantService = tenantService;
    private readonly IOwnerService _ownerService = ownerService;
    private readonly IIncomeRecordService _incomeRecordService = incomeRecordService;
    private readonly IExpenseRecordService _expenseRecordService = expenseRecordService;
    private readonly IMaintenanceRequestService _maintenanceRequestService = maintenanceRequestService;
    private readonly IEquipmentService _equipmentService = equipmentService;
    private readonly IBulkUploadProgressBroadcaster _progressBroadcaster = progressBroadcaster;
    private readonly ILogger<BulkUploadService> _logger = logger;

    // ─────────────────────────────────────────────────────────────────────────
    // Start / enqueue
    // ─────────────────────────────────────────────────────────────────────────

    public async Task<BulkUploadViewModel> StartAsync(BulkUploadStartRequest request, CancellationToken cancellationToken)
    {
        var moduleName = ToModuleString(request.Module);
        if (string.IsNullOrWhiteSpace(moduleName))
        {
            throw BulkUploadException.BadRequestException(
                $"Unsupported module '{request.Module}'. Valid modules: apartments, tenants, owners, income, expenses, maintenance, equipment.");
        }

        if (string.IsNullOrWhiteSpace(request.FileUrl))
        {
            throw BulkUploadException.BadRequestException("FileUrl is required. Upload the XLSX file first (POST /api/upload/xlsx) and pass the returned URL.");
        }

        var fileUrl = NormalizeUploadUrl(request.FileUrl);
        var attachmentsZipUrl = request.AttachmentsZipUrl == null ? null : NormalizeUploadUrl(request.AttachmentsZipUrl);
        if (attachmentsZipUrl != null)
        {
            if (request.Module is BulkUploadModule.Apartments or BulkUploadModule.Owners or BulkUploadModule.ChargeHistory)
            {
                throw BulkUploadException.BadRequestException($"Attachments zip is not supported for {moduleName}.");
            }

            ResolveAttachmentsZipPath(attachmentsZipUrl);
        }

        var record = new BulkUpload
        {
            Id = Guid.NewGuid(),
            Module = moduleName,
            Status = BulkUploadStatus.Processing.ToString(),
            OriginalFileUrl = fileUrl,
            AttachmentsZipUrl = attachmentsZipUrl,
            TotalCount = 0,
            SuccessCount = 0,
            FailedCount = 0,
            StartedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedBy = _currentUser.GetCurrentUserId()
        };

        await _unitOfWork.BulkUploadRepository.AddAsync(record);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _bulkUploadQueue.Enqueue(record.Id);

        return ToViewModel(record);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Background processing
    // ─────────────────────────────────────────────────────────────────────────

    public async Task<List<Guid>> GetInterruptedJobIdsAsync(CancellationToken cancellationToken)
    {
        var stuck = await _unitOfWork.BulkUploadRepository.GetAllAsync(
            x => x.Status == BulkUploadStatus.Processing.ToString() && !x.FinishedAt.HasValue);
        return stuck.Select(x => x.Id).ToList();
    }

    public async Task ProcessAsync(Guid bulkUploadId, CancellationToken cancellationToken)
    {
        var record = await _unitOfWork.BulkUploadRepository.FirstOrDefaultAsync(x => x.Id == bulkUploadId);
        if (record == null)
        {
            return;
        }

        // The background job runs in its own DI scope with no HttpContext, so ICurrentUser can't
        // resolve a user from claims. Since ICurrentUser is scoped and shared by every service
        // resolved in this job's scope, overriding it here makes every record created below
        // (Apartment/Tenant/Owner/etc.) attribute CreatedBy to the user who started the upload.
        if (record.CreatedBy.HasValue && record.CreatedBy.Value != Guid.Empty)
        {
            _currentUser.SetCurrentUserId(record.CreatedBy.Value);
        }

        record.Status = BulkUploadStatus.Processing.ToString();
        record.StartedAt = DateTime.UtcNow;
        record.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.BulkUploadRepository.Update(record); // entity loaded AsNoTracking -> re-attach
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        List<string> headers = null;
        List<List<string>> rows = null;

        try
        {
            (headers, rows) = ReadXlsx(record.OriginalFileUrl);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Bulk upload {BulkUploadId} ({Module}) failed while reading the uploaded file.", record.Id, record.Module);
            record.GlobalError = ToReadableError(ex);
            record.Status = BulkUploadStatus.Failed.ToString();
            record.FinishedAt = DateTime.UtcNow;
            record.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.BulkUploadRepository.Update(record);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return;
        }

        try
        {
            var headerIndex = CsvHelper.BuildHeaderIndex(headers);

            // Global check: mandatory columns must be present
            var missing = RequiredColumns(record.Module)
                .Where(h => !headerIndex.ContainsKey(CsvHelper.NormalizeHeader(h)))
                .ToList();

            if (missing.Count > 0)
            {
                var globalError = $"Missing required column(s): {string.Join(", ", missing)}. Download the template for '{record.Module}' to see the exact column names.";
                record.GlobalError = globalError;
                record.Status = BulkUploadStatus.Failed.ToString();

                var processed = new List<List<string>> { headers.Concat(new[] { "status", "error" }).ToList() };
                var total = 0;
                foreach (var row in rows.Skip(1))
                {
                    if (row.All(string.IsNullOrWhiteSpace))
                    {
                        continue;
                    }
                    total++;
                    processed.Add(PadAndAppendStatus(row, headers.Count, "Failed", globalError));
                }

                record.TotalCount = total;
                record.SuccessCount = 0;
                record.FailedCount = total;
                record.ProcessedFileUrl = await WriteProcessedXlsxAsync(record.Id, processed, cancellationToken);
                record.FinishedAt = DateTime.UtcNow;
                record.UpdatedAt = DateTime.UtcNow;
                _unitOfWork.BulkUploadRepository.Update(record);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                return;
            }

            var moduleEnum = ToModuleEnum(record.Module) ?? BulkUploadModule.Apartments;

            using var attachmentsZip = record.AttachmentsZipUrl == null
                ? null
                : ZipFile.OpenRead(ResolveAttachmentsZipPath(record.AttachmentsZipUrl));
            var attachmentEntries = attachmentsZip == null
                ? null
                : BulkAttachmentZip.GetFiles(attachmentsZip).ToDictionary(file => file.FileName, file => file.Entry, StringComparer.OrdinalIgnoreCase);
            var storedAttachments = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var setting = attachmentsZip == null
                ? null
                : await _unitOfWork.SettingRepository.FirstOrDefaultAsync(x => true);
            var maxFileSizeMb = setting?.BulkZipMaxFileSizeMb ?? BulkAttachmentLimits.DefaultFileSizeMb;

            // Preload name->ID lookups once per job so rows can reference buildings,
            // owners and apartments by name/number instead of GUIDs.
            var lookup = await BuildLookupAsync(cancellationToken);

            var processedList = new List<List<string>> { headers.Concat(new[] { "status", "error" }).ToList() };

            var validRows = rows.Skip(1).Where(r => !r.All(string.IsNullOrWhiteSpace)).ToList();
            var totalRows = validRows.Count;
            var success = 0;
            var failed = 0;
            var processedCount = 0;

            record.TotalCount = totalRows;
            record.ProgressPercentage = 0;
            _unitOfWork.BulkUploadRepository.Update(record);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _progressBroadcaster.PublishProgress(new BulkUploadProgressEvent
            {
                TrackId = record.Id,
                Module = moduleEnum,
                Status = BulkUploadStatus.Processing,
                TotalCount = totalRows,
                ProcessedCount = 0,
                SuccessCount = 0,
                FailedCount = 0,
                ProgressPercentage = 0
            });

            var rowNumber = 1; // header is row 1, so data rows start at 2
            foreach (var row in validRows)
            {
                rowNumber++;
                var (request, errors) = ParseRow(record.Module, row, headerIndex, lookup);

                if (request != null && errors.Count == 0)
                {
                    errors.AddRange(await ValidateRowAsync(request, cancellationToken));
                }

                if (request == null || errors.Count > 0)
                {
                    failed++;
                    processedList.Add(PadAndAppendStatus(row, headers.Count, "Failed", string.Join("; ", errors.Distinct())));
                }
                else
                {
                    try
                    {
                        await ResolveRowAttachmentAsync(request, attachmentEntries, storedAttachments, maxFileSizeMb, cancellationToken);
                        await CreateRecord(record.Module, request, lookup, cancellationToken);
                        success++;
                        processedList.Add(PadAndAppendStatus(row, headers.Count, "Success", string.Empty));
                    }
                    catch (Exception ex)
                    {
                        // Log the full exception (not the row's raw field values - those can hold
                        // PII like phone/ID/bank numbers) so the real cause is recoverable from
                        // server logs even when ToReadableError falls back to a generic message.
                        _logger.LogError(ex, "Bulk upload {BulkUploadId} ({Module}) row {RowNumber} failed.", record.Id, record.Module, rowNumber);
                        _unitOfWork.ClearChangeTracker();
                        failed++;
                        processedList.Add(PadAndAppendStatus(row, headers.Count, "Failed", ToReadableError(ex)));
                    }
                }

                processedCount = success + failed;
                var pct = totalRows > 0 ? (int)Math.Round((double)processedCount / totalRows * 100) : 100;
                record.ProgressPercentage = Math.Min(pct, 99); // 100% is reserved for Finished state
                record.SuccessCount = success;
                record.FailedCount = failed;

                _progressBroadcaster.PublishProgress(new BulkUploadProgressEvent
                {
                    TrackId = record.Id,
                    Module = moduleEnum,
                    Status = BulkUploadStatus.Processing,
                    TotalCount = totalRows,
                    ProcessedCount = processedCount,
                    SuccessCount = success,
                    FailedCount = failed,
                    ProgressPercentage = record.ProgressPercentage
                });
            }

            var processedUrl = await WriteProcessedXlsxAsync(record.Id, processedList, cancellationToken);

            record.TotalCount = totalRows;
            record.SuccessCount = success;
            record.FailedCount = failed;
            record.ProgressPercentage = 100;
            record.ProcessedFileUrl = processedUrl;
            record.Status = BulkUploadStatus.Finished.ToString();
            record.FinishedAt = DateTime.UtcNow;
            record.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.BulkUploadRepository.Update(record);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _progressBroadcaster.PublishProgress(new BulkUploadProgressEvent
            {
                TrackId = record.Id,
                Module = moduleEnum,
                Status = BulkUploadStatus.Finished,
                TotalCount = totalRows,
                ProcessedCount = totalRows,
                SuccessCount = success,
                FailedCount = failed,
                ProgressPercentage = 100,
                ProcessedFileUrl = processedUrl
            });
        }
        catch (Exception ex)
        {
            var moduleEnum = ToModuleEnum(record.Module) ?? BulkUploadModule.Apartments;
            _logger.LogError(ex, "Bulk upload {BulkUploadId} ({Module}) failed.", record.Id, record.Module);
            record.GlobalError = ToReadableError(ex);
            record.Status = BulkUploadStatus.Failed.ToString();
            record.FinishedAt = DateTime.UtcNow;
            record.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.BulkUploadRepository.Update(record);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _progressBroadcaster.PublishProgress(new BulkUploadProgressEvent
            {
                TrackId = record.Id,
                Module = moduleEnum,
                Status = BulkUploadStatus.Failed,
                TotalCount = record.TotalCount,
                ProcessedCount = record.SuccessCount + record.FailedCount,
                SuccessCount = record.SuccessCount,
                FailedCount = record.FailedCount,
                ProgressPercentage = record.ProgressPercentage,
                GlobalError = record.GlobalError
            });
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Status queries
    // ─────────────────────────────────────────────────────────────────────────

    public async Task<List<BulkUploadViewModel>> GetStatusAsync(BulkUploadModule? module, CancellationToken cancellationToken)
    {
        var records = await _unitOfWork.BulkUploadRepository.GetAllAsync();
        var query = records.AsQueryable();

        if (module.HasValue)
        {
            var moduleName = ToModuleString(module.Value);
            query = query.Where(x => x.Module.Equals(moduleName, StringComparison.OrdinalIgnoreCase));
        }

        return query
            .OrderByDescending(x => x.CreatedAt)
            .Select(ToViewModel)
            .ToList();
    }

    public async Task<BulkUploadViewModel> GetStatusByIdAsync(Guid bulkUploadId, CancellationToken cancellationToken)
    {
        var record = await _unitOfWork.BulkUploadRepository.FirstOrDefaultAsync(x => x.Id == bulkUploadId)
            ?? throw BulkUploadException.NotFoundException($"Bulk upload with ID '{bulkUploadId}' was not found.");

        return ToViewModel(record);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Templates
    // ─────────────────────────────────────────────────────────────────────────

    public async Task<byte[]> GetTemplateAsync(BulkUploadModule module, CancellationToken cancellationToken)
    {
        var moduleName = ToModuleString(module);
        if (string.IsNullOrWhiteSpace(moduleName))
        {
            throw BulkUploadException.BadRequestException($"Unsupported module '{module}'.");
        }

        return await Task.FromResult(XlsxHelper.BuildXlsx(new[]
        {
            ("Template", TemplateRows(moduleName)),
            ("Valid values", ValidValueRows(moduleName))
        }));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // XLSX reading / writing
    // ─────────────────────────────────────────────────────────────────────────

    private (List<string> headers, List<List<string>> rows) ReadXlsx(string fileUrl)
    {
        var localPath = ResolveLocalFilePath(fileUrl);
        if (!File.Exists(localPath))
        {
            throw BulkUploadException.BadRequestException(
                $"Uploaded XLSX file could not be found on the server ('{localPath}'). Please upload the file again via POST /api/upload/xlsx.");
        }

        using var stream = new FileStream(localPath, FileMode.Open, FileAccess.Read);
        var rows = XlsxHelper.ReadRows(stream);

        if (rows.Count < 2)
        {
            throw BulkUploadException.BadRequestException(
                "The XLSX file must contain a header row followed by at least one data row.");
        }

        return (rows[0], rows);
    }

    private async Task<string> WriteProcessedXlsxAsync(Guid bulkUploadId, List<List<string>> rows, CancellationToken cancellationToken)
    {
        var xlsxBytes = XlsxHelper.BuildXlsx(rows, "Processed");
        var fileName = $"bulk_processed_{bulkUploadId}.xlsx";
        var bulkFolder = (_appSettings.FileStorageSettings.BulkUploadPath ?? "bulk-upload").Trim('/');
        var storagePath = Path.Combine(_environment.ContentRootPath, bulkFolder);
        var filePath = Path.Combine(storagePath, fileName);

        if (!Directory.Exists(storagePath))
        {
            Directory.CreateDirectory(storagePath);
        }

        await File.WriteAllBytesAsync(filePath, xlsxBytes, cancellationToken);

        var baseUrl = !string.IsNullOrWhiteSpace(_appSettings.BaseURL)
            ? _appSettings.BaseURL.TrimEnd('/')
            : _appSettings.AppUrl?.TrimEnd('/') ?? string.Empty;

        return $"{baseUrl}/{bulkFolder}/{fileName}";
    }

    private static string NormalizeUploadUrl(string fileUrl)
    {
        var trimmed = fileUrl.Trim();
        var matches = Regex.Matches(trimmed, @"https?://", RegexOptions.IgnoreCase);
        return matches.Count > 1 ? trimmed[..matches[1].Index] : trimmed;
    }

    private string ResolveAttachmentsZipPath(string zipUrl)
    {
        const string error = "The attachments zip could not be found. Upload it again via POST /api/upload/attachments-zip.";
        if (zipUrl.Length == 0 || zipUrl.Length > 1000)
        {
            throw BulkUploadException.BadRequestException(error);
        }

        var path = ResolveLocalFilePath(zipUrl, bulkFolderOnly: true);
        if (!string.Equals(Path.GetExtension(path), ".zip", StringComparison.OrdinalIgnoreCase) || !File.Exists(path))
        {
            throw BulkUploadException.BadRequestException(error);
        }

        return path;
    }

    private string ResolveLocalFilePath(string fileUrl, bool bulkFolderOnly = false)
    {
        string relativePath;
        if (Uri.TryCreate(fileUrl, UriKind.Absolute, out var uri))
        {
            relativePath = uri.LocalPath.TrimStart('/');
        }
        else
        {
            relativePath = fileUrl.TrimStart('/');
        }

        if (!bulkFolderOnly)
        {
            var fullPath = Path.Combine(_environment.ContentRootPath, relativePath);
            if (File.Exists(fullPath))
            {
                return fullPath;
            }
        }

        var fileName = Path.GetFileName(relativePath);
        var bulkFolder = (_appSettings.FileStorageSettings.BulkUploadPath ?? "bulk-upload").Trim('/');
        var fallbackBulkPath = Path.Combine(_environment.ContentRootPath, bulkFolder, fileName);
        if (bulkFolderOnly || File.Exists(fallbackBulkPath))
        {
            return fallbackBulkPath;
        }

        var imageFolder = (_appSettings.FileStorageSettings.ImagePath ?? "image").Trim('/');
        var fallbackImagePath = Path.Combine(_environment.ContentRootPath, imageFolder, fileName);
        if (File.Exists(fallbackImagePath))
        {
            return fallbackImagePath;
        }

        return fallbackBulkPath;
    }

    private async Task ResolveRowAttachmentAsync(
        object request,
        Dictionary<string, ZipArchiveEntry>? entries,
        Dictionary<string, string> storedAttachments,
        int maxFileSizeMb,
        CancellationToken cancellationToken)
    {
        Task<string?> Resolve(string? value) =>
            ResolveAttachmentAsync(value, entries, storedAttachments, maxFileSizeMb, cancellationToken);

        switch (request)
        {
            case TenantCreateRequest tenant:
                tenant.IdProofAttachmentUrl = await Resolve(tenant.IdProofAttachmentUrl);
                break;
            case IncomeRecordCreateRequest income:
                income.AttachmentUrl = await Resolve(income.AttachmentUrl);
                break;
            case ExpenseRecordCreateRequest expense:
                expense.AttachmentUrl = await Resolve(expense.AttachmentUrl);
                break;
            case EquipmentCreateRequest equipment:
                equipment.AttachmentUrl = await Resolve(equipment.AttachmentUrl);
                break;
            case MaintenanceRequestCreateRequest maintenance:
                maintenance.ReceiptAttachmentUrl = await Resolve(maintenance.ReceiptAttachmentUrl);
                break;
        }
    }

    private async Task<string?> ResolveAttachmentAsync(
        string? value,
        Dictionary<string, ZipArchiveEntry>? entries,
        Dictionary<string, string> storedAttachments,
        int maxFileSizeMb,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(value) ||
            value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return value;
        }

        if (value.Contains('\\') || value.Contains(":/", StringComparison.Ordinal) ||
            value.StartsWith('/') || value.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            throw BulkUploadException.BadRequestException(
                $"'{value}' is a file path on a computer and can't be opened online. Put the file in the attachments zip and write only its file name (e.g. receipt.pdf).");
        }

        if (entries == null)
        {
            throw BulkUploadException.BadRequestException(
                $"Attachment '{value}' needs the attachments zip. Upload a zip that contains this file.");
        }

        if (storedAttachments.TryGetValue(value, out var storedUrl))
        {
            return storedUrl;
        }

        if (!entries.TryGetValue(value, out var entry))
        {
            throw BulkUploadException.BadRequestException($"File '{value}' was not found in the attachments zip.");
        }

        var extension = Path.GetExtension(value).ToLowerInvariant();
        if (!BulkAttachmentLimits.IsAllowedExtension(extension))
        {
            throw BulkUploadException.BadRequestException($"Attachment '{value}' has an unsupported file type.");
        }

        var folder = BulkAttachmentLimits.IsImageExtension(extension)
            ? _appSettings.FileStorageSettings.ImagePath ?? "image"
            : _appSettings.FileStorageSettings.DocumentPath ?? "document";
        var maxBytes = maxFileSizeMb * BulkAttachmentLimits.BytesPerMb;
        var url = await UploadFileStorage.SaveAsync(_appSettings, _environment.ContentRootPath, extension, folder, async (destination, token) =>
        {
            using var source = entry.Open();
            var buffer = new byte[81920];
            long bytesCopied = 0;
            int bytesRead;
            while ((bytesRead = await source.ReadAsync(buffer.AsMemory(), token)) > 0)
            {
                bytesCopied += bytesRead;
                if (bytesCopied > maxBytes)
                {
                    throw BulkUploadException.BadRequestException($"Attachment '{value}' exceeds the {maxFileSizeMb} MB per-file limit.");
                }

                await destination.WriteAsync(buffer.AsMemory(0, bytesRead), token);
            }
        }, cancellationToken);

        storedAttachments.Add(value, url);
        return url;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Per-module: required columns + row parsing + create dispatch
    // ─────────────────────────────────────────────────────────────────────────

    private static string[] RequiredColumns(string module) => module.ToLowerInvariant() switch
    {
        "chargehistory" => new[] { "BuildingName", "FlatNumber", "ChargeType", "Amount", "EffectiveFrom" },
        "apartments" => new[] { "BuildingName", "OwnerName", "NestawayId", "FlatNumber", "ApartmentType" },
        "tenants" => new[] { "BuildingName", "FlatNumber", "FullName", "Phone", "IdType", "IdNumber", "MoveInDate", "LeaseStartDate", "MonthlyRent" },
        "owners" => new[] { "FullName", "Phone", "Email", "IdType", "IdNumber", "BankName", "AccountNumber", "IfscCode" },
        "income" => new[] { "IncomeEntity", "IncomeType", "Amount", "PaymentDate", "PaymentMethod", "Status" },
        "expenses" => new[] { "Category", "ExpenseHead", "SpecificItem", "Nature", "Amount", "Entity", "BuildingName", "ExpenseDate", "PaymentMethod", "Status" },
        "maintenance" => new[] { "Title", "Description", "Category", "Priority", "BuildingName", "Status", "EstimatedCost", "ScheduledDate" },
        "equipment" => new[] { "BuildingName", "Name", "Type", "Brand", "InstallDate", "Status" },
        _ => Array.Empty<string>()
    };

    private static (object? request, List<string> errors) ParseRow(string module, List<string> row, Dictionary<string, int> headerIndex, BulkLookup lookup)
    {
        // Check cells separately from columns: zero/default enum values cannot stand in for missing data.
        var missing = RequiredColumns(module)
            .Where(column => !(module.Equals("expenses", StringComparison.OrdinalIgnoreCase) && column == "Category"))
            .Where(column => string.IsNullOrWhiteSpace(CsvHelper.GetValue(row, headerIndex, column)))
            .Select(column => $"{column} is required.")
            .ToList();
        if (missing.Count > 0) return (null, missing);

        return module.ToLowerInvariant() switch
        {
            "chargehistory" => ParseChargeHistory(row, headerIndex, lookup),
            "apartments" => ParseApartment(row, headerIndex, lookup),
            "tenants" => ParseTenant(row, headerIndex, lookup),
            "owners" => ParseOwner(row, headerIndex),
            "income" => ParseIncome(row, headerIndex, lookup),
            "expenses" => ParseExpense(row, headerIndex, lookup),
            "maintenance" => ParseMaintenance(row, headerIndex, lookup),
            "equipment" => ParseEquipment(row, headerIndex, lookup),
            _ => (null, new List<string> { "Unsupported module." })
        };
    }

    private async Task<IEnumerable<string>> ValidateRowAsync(object request, CancellationToken cancellationToken)
    {
        var result = request switch
        {
            ChargeHistoryRow value => await chargeRangeValidator.ValidateAsync(value.Request, cancellationToken),
            ApartmentCreateRequest value => await apartmentValidator.ValidateAsync(value, cancellationToken),
            TenantCreateRequest value => await tenantValidator.ValidateAsync(value, cancellationToken),
            OwnerCreateRequest value => await ownerValidator.ValidateAsync(value, cancellationToken),
            IncomeRecordCreateRequest value => await incomeRecordValidator.ValidateAsync(value, cancellationToken),
            ExpenseRecordCreateRequest value => await expenseRecordValidator.ValidateAsync(value, cancellationToken),
            MaintenanceRequestCreateRequest value => await maintenanceRequestValidator.ValidateAsync(value, cancellationToken),
            EquipmentCreateRequest value => await equipmentValidator.ValidateAsync(value, cancellationToken),
            _ => throw BulkUploadException.BadRequestException("Unsupported module.")
        };
        return result.Errors.Select(error => error.ErrorMessage).Distinct();
    }

    private async Task CreateRecord(string module, object request, BulkLookup lookup, CancellationToken cancellationToken)
    {
        switch (module.ToLowerInvariant())
        {
            case "chargehistory":
                // Repeated rows can update the same detached apartment/range in this job scope.
                _unitOfWork.ClearChangeTracker();
                var chargeRow = (ChargeHistoryRow)request;
                await _apartmentService.AddChargeRange(chargeRow.ApartmentId, chargeRow.Request, cancellationToken);
                break;

            case "apartments":
                var aptReq = (ApartmentCreateRequest)request;
                await _apartmentService.Create(aptReq, cancellationToken);
                var createdApt = await _unitOfWork.ApartmentRepository.FirstOrDefaultAsync(a => a.BuildingId == aptReq.BuildingId && a.FlatNumber == aptReq.FlatNumber);
                if (createdApt != null)
                {
                    lookup.Apartments[(aptReq.BuildingId, NormalizeName(aptReq.FlatNumber))] = createdApt.Id;
                }
                break;

            case "tenants":
                await _tenantService.Create((TenantCreateRequest)request, cancellationToken);
                break;

            case "owners":
                var ownerReq = (OwnerCreateRequest)request;
                await _ownerService.Create(ownerReq, cancellationToken);
                var createdOwner = await _unitOfWork.OwnerRepository.FirstOrDefaultAsync(o => o.FullName == ownerReq.FullName);
                if (createdOwner != null)
                {
                    lookup.Owners[NormalizeName(ownerReq.FullName)] = createdOwner.Id;
                }
                break;

            case "income":
                await _incomeRecordService.Create((IncomeRecordCreateRequest)request, cancellationToken);
                break;

            case "expenses":
                await _expenseRecordService.Create((ExpenseRecordCreateRequest)request, cancellationToken);
                break;

            case "maintenance":
                await _maintenanceRequestService.Create((MaintenanceRequestCreateRequest)request, cancellationToken);
                break;

            case "equipment":
                var eqReq = (EquipmentCreateRequest)request;
                await _equipmentService.Create(eqReq, cancellationToken);
                var createdEq = await _unitOfWork.EquipmentRepository.FirstOrDefaultAsync(e => e.BuildingId == eqReq.BuildingId && e.Name == eqReq.Name);
                if (createdEq != null)
                {
                    lookup.Equipment[NormalizeName(eqReq.Name)] = createdEq.Id;
                }
                break;

            default:
                throw BulkUploadException.BadRequestException("Unsupported module.");
        }
    }

    // ── Apartments ──────────────────────────────────────────────────────────

    private sealed record ChargeHistoryRow(Guid ApartmentId, ApartmentChargeRangeCreateRequest Request);

    private static (object?, List<string>) ParseChargeHistory(List<string> row, Dictionary<string, int> h, BulkLookup lookup)
    {
        var errors = new List<string>();
        var apartmentId = ResolveApartment(row, h, lookup, errors);
        var request = new ApartmentChargeRangeCreateRequest
        {
            ChargeType = GetEnum<ApartmentChargeType>(row, h, "ChargeType", "ChargeType", errors) ?? default,
            Amount = GetDecimal(row, h, "Amount", "Amount", errors),
            EffectiveFrom = GetDate(row, h, "EffectiveFrom", "EffectiveFrom", errors) ?? default,
            EffectiveTo = GetDate(row, h, "EffectiveTo", "EffectiveTo", errors)
        };
        return (new ChargeHistoryRow(apartmentId, request), errors);
    }

    private static (object?, List<string>) ParseApartment(List<string> row, Dictionary<string, int> h, BulkLookup lookup)
    {
        var errors = new List<string>();
        var req = new ApartmentCreateRequest
        {
            BuildingId = ResolveBuilding(row, h, lookup, errors),
            OwnerId = ResolveOwner(row, h, lookup, errors),
            NestawayId = GetRequired(row, h, "NestawayId", "NestawayId", errors),
            FlatNumber = GetRequired(row, h, "FlatNumber", "FlatNumber", errors),
            ApartmentType = GetRequired(row, h, "ApartmentType", "ApartmentType", errors),
            Floor = GetInt(row, h, "Floor", "Floor", 0, errors) ?? 0,
            AreaSqft = GetOptionalDecimal(row, h, "AreaSqft", "AreaSqft", errors),
            Bedrooms = GetInt(row, h, "Bedrooms", "Bedrooms", errors),
            Bathrooms = GetInt(row, h, "Bathrooms", "Bathrooms", errors),
            HasBalcony = GetBool(row, h, "HasBalcony", "HasBalcony", false, errors),
            ParkingSlot = GetOptional(row, h, "ParkingSlot"),
            ExpectedRent = GetDecimal(row, h, "ExpectedRent", "ExpectedRent", 0m, errors),
            MaintenanceCharge = GetDecimal(row, h, "MaintenanceCharge", "MaintenanceCharge", 0m, errors),
            WaterCharge = GetDecimal(row, h, "WaterCharge", "WaterCharge", 0m, errors),
            Notes = GetOptional(row, h, "Notes"),
            LeaseStartDate = GetDate(row, h, "LeaseStartDate", "LeaseStartDate", errors)?.Date
        };

        return (errors.Count > 0 ? null : req, errors);
    }

    // ── Tenants ─────────────────────────────────────────────────────────────

    private static (object?, List<string>) ParseTenant(List<string> row, Dictionary<string, int> h, BulkLookup lookup)
    {
        var errors = new List<string>();
        var req = new TenantCreateRequest
        {
            BuildingId = ResolveBuilding(row, h, lookup, errors),
            ApartmentId = ResolveApartment(row, h, lookup, errors),
            FullName = GetRequired(row, h, "FullName", "FullName", errors),
            Phone = GetRequired(row, h, "Phone", "Phone", errors),
            Email = GetOptional(row, h, "Email"),
            IdType = GetEnum<OwnerIdType>(row, h, "IdType", "IdType", errors) ?? default,
            IdNumber = GetRequired(row, h, "IdNumber", "IdNumber", errors),
            IdProofAttachmentUrl = GetOptional(row, h, "IdProofAttachmentUrl"),
            MoveInDate = GetDate(row, h, "MoveInDate", "MoveInDate", errors) ?? default,
            LeaseStartDate = GetDate(row, h, "LeaseStartDate", "LeaseStartDate", errors) ?? default,
            LeaseEndDate = GetDate(row, h, "LeaseEndDate", "LeaseEndDate", errors),
            MonthlyRent = GetDecimal(row, h, "MonthlyRent", "MonthlyRent", 0m, errors),
            SecurityDeposit = GetOptionalDecimal(row, h, "SecurityDeposit", "SecurityDeposit", errors),
            EmergencyContactName = GetOptional(row, h, "EmergencyContactName"),
            EmergencyContactPhone = GetOptional(row, h, "EmergencyContactPhone"),
            Status = GetEnum<TenantStatus>(row, h, "Status", "Status", errors),
            Notes = GetOptional(row, h, "Notes")
        };

        return (errors.Count > 0 ? null : req, errors);
    }

    // ── Owners ──────────────────────────────────────────────────────────────

    private static (object?, List<string>) ParseOwner(List<string> row, Dictionary<string, int> h)
    {
        var errors = new List<string>();
        var req = new OwnerCreateRequest
        {
            FullName = GetRequired(row, h, "FullName", "FullName", errors),
            Phone = GetRequired(row, h, "Phone", "Phone", errors),
            Email = GetRequired(row, h, "Email", "Email", errors),
            City = GetOptional(row, h, "City"),
            Address = GetOptional(row, h, "Address"),
            IdType = GetEnum<OwnerIdType>(row, h, "IdType", "IdType", errors) ?? default,
            IdNumber = GetRequired(row, h, "IdNumber", "IdNumber", errors),
            BankName = GetRequired(row, h, "BankName", "BankName", errors),
            AccountNumber = GetRequired(row, h, "AccountNumber", "AccountNumber", errors),
            IfscCode = GetRequired(row, h, "IfscCode", "IfscCode", errors),
            Status = GetEnum<OwnerStatus>(row, h, "Status", "Status", errors) ?? OwnerStatus.Active,
            Notes = GetOptional(row, h, "Notes")
        };

        return (errors.Count > 0 ? null : req, errors);
    }

    // ── Income ──────────────────────────────────────────────────────────────

    private static (object?, List<string>) ParseIncome(List<string> row, Dictionary<string, int> h, BulkLookup lookup)
    {
        var errors = new List<string>();
        var entity = GetEnum<IncomeEntity>(row, h, "IncomeEntity", "IncomeEntity", errors);

        Guid? buildingId = null;
        Guid? apartmentId = null;
        if (entity == IncomeEntity.ApartmentWise)
        {
            buildingId = ResolveBuilding(row, h, lookup, errors);
            apartmentId = ResolveApartment(row, h, lookup, errors);
        }

        var req = new IncomeRecordCreateRequest
        {
            IncomeEntity = entity,
            IncomeType = GetEnum<IncomeType>(row, h, "IncomeType", "IncomeType", errors),
            Amount = GetDecimal(row, h, "Amount", "Amount", errors),
            BuildingId = buildingId,
            ApartmentId = apartmentId,
            PaymentDate = GetDate(row, h, "PaymentDate", "PaymentDate", errors),
            PaymentMethod = GetEnum<IncomePaymentMethod>(row, h, "PaymentMethod", "PaymentMethod", errors),
            TransactionReference = GetOptional(row, h, "TransactionReference"),
            Status = GetEnum<IncomeStatus>(row, h, "Status", "Status", errors),
            Notes = GetOptional(row, h, "Notes"),
            AttachmentUrl = GetOptional(row, h, "AttachmentUrl")
        };

        return (errors.Count > 0 ? null : req, errors);
    }

    // ── Expenses ────────────────────────────────────────────────────────────

    private static (object?, List<string>) ParseExpense(List<string> row, Dictionary<string, int> h, BulkLookup lookup)
    {
        var errors = new List<string>();
        var req = new ExpenseRecordCreateRequest
        {
            Category = GetExpenseCategory(row, h, errors),
            ExpenseHead = GetRequired(row, h, "ExpenseHead", "ExpenseHead", errors),
            SpecificItem = GetRequired(row, h, "SpecificItem", "SpecificItem", errors),
            VendorId = ResolveOptionalVendor(row, h, lookup, errors),
            Nature = GetEnum<ExpenseNature>(row, h, "Nature", "Nature", errors),
            Amount = GetDecimal(row, h, "Amount", "Amount", errors),
            Entity = GetEnum<ExpenseEntity>(row, h, "Entity", "Entity", errors),
            BuildingId = ResolveBuilding(row, h, lookup, errors),
            ApartmentId = ResolveOptionalApartment(row, h, lookup, errors),
            ExpenseDate = GetDate(row, h, "ExpenseDate", "ExpenseDate", errors),
            PaymentMethod = GetRequired(row, h, "PaymentMethod", "PaymentMethod", errors),
            Status = GetEnum<ExpenseStatus>(row, h, "Status", "Status", errors),
            Reference = GetOptional(row, h, "Reference"),
            AttachmentUrl = GetOptional(row, h, "AttachmentUrl"),
            Description = GetOptional(row, h, "Description"),
            TankerNumber = GetOptional(row, h, "TankerNumber"),
            TimeOfDelivery = GetOptional(row, h, "TimeOfDelivery"),
            DeliveryDriverName = GetOptional(row, h, "DeliveryDriverName"),
            ManagerInAttendance = GetOptional(row, h, "ManagerInAttendance"),
            LitersFilled = string.IsNullOrWhiteSpace(CsvHelper.GetValue(row, h, "LitersFilled"))
                ? null
                : GetInt(row, h, "LitersFilled", "LitersFilled", errors)
        };

        if (req.Entity == ExpenseEntity.ApartmentSpecific && !req.ApartmentId.HasValue)
        {
            errors.Add("FlatNumber is required when Entity is ApartmentSpecific.");
        }

        return (errors.Count > 0 ? null : req, errors);
    }

    private static ExpenseCategory GetExpenseCategory(List<string> row, Dictionary<string, int> h, List<string> errors)
    {
        if (!string.IsNullOrWhiteSpace(CsvHelper.GetValue(row, h, "Category")))
            return GetEnum<ExpenseCategory>(row, h, "Category", "Category", errors) ?? default;

        var head = ReferenceLists.FindExpenseHead(CsvHelper.GetValue(row, h, "ExpenseHead"));
        if (head?.Category is { } category) return category;
        errors.Add(head == null
            ? ReferenceLists.InvalidValue(CsvHelper.GetValue(row, h, "ExpenseHead"), "Expense Head", ReferenceLists.ExpenseHeadNames)
            : "Category is required.");
        return default;
    }

    // ── Maintenance ─────────────────────────────────────────────────────────

    private static (object?, List<string>) ParseMaintenance(List<string> row, Dictionary<string, int> h, BulkLookup lookup)
    {
        var errors = new List<string>();
        var req = new MaintenanceRequestCreateRequest
        {
            Title = GetRequired(row, h, "Title", "Title", errors),
            Description = GetRequired(row, h, "Description", "Description", errors),
            Category = GetRequired(row, h, "Category", "Category", errors),
            Priority = GetEnum<MaintenancePriority>(row, h, "Priority", "Priority", errors),
            BuildingId = ResolveBuilding(row, h, lookup, errors),
            ApartmentId = ResolveOptionalApartment(row, h, lookup, errors),
            VendorId = ResolveOptionalVendor(row, h, lookup, errors),
            EquipmentId = ResolveOptionalEquipment(row, h, lookup, errors),
            Status = GetEnum<MaintenanceStatus>(row, h, "Status", "Status", errors),
            EstimatedCost = GetDecimal(row, h, "EstimatedCost", "EstimatedCost", errors),
            AnnualCost = GetDecimal(row, h, "AnnualCost", "AnnualCost", 0m, errors),
            ScheduledDate = GetDate(row, h, "ScheduledDate", "ScheduledDate", errors),
            StartDate = GetDate(row, h, "StartDate", "StartDate", errors),
            RecurrenceFrequency = GetEnum<MaintenanceRecurrenceFrequency>(row, h, "RecurrenceFrequency", "RecurrenceFrequency", errors),
            ReceiptAttachmentUrl = GetOptional(row, h, "ReceiptAttachmentUrl"),
            Notes = GetOptional(row, h, "Notes")
        };

        return (errors.Count > 0 ? null : req, errors);
    }

    // ── Equipment ───────────────────────────────────────────────────────────

    private static (object?, List<string>) ParseEquipment(List<string> row, Dictionary<string, int> h, BulkLookup lookup)
    {
        var errors = new List<string>();
        var req = new EquipmentCreateRequest
        {
            BuildingId = ResolveBuilding(row, h, lookup, errors),
            Name = GetRequired(row, h, "Name", "Name", errors),
            Type = GetRequired(row, h, "Type", "Type", errors),
            Brand = GetRequired(row, h, "Brand", "Brand", errors),
            Model = GetOptional(row, h, "Model"),
            SerialNumber = GetOptional(row, h, "SerialNumber"),
            InstallDate = GetDate(row, h, "InstallDate", "InstallDate", errors) ?? default,
            WarrantyExpiryDate = GetDate(row, h, "WarrantyExpiryDate", "WarrantyExpiryDate", errors),
            Status = GetRequired(row, h, "Status", "Status", errors),
            Notes = GetOptional(row, h, "Notes"),
            AttachmentUrl = GetOptional(row, h, "AttachmentUrl")
        };

        return (errors.Count > 0 ? null : req, errors);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Name -> ID lookups (bulk uploads reference records by name/number, not GUIDs)
    // ─────────────────────────────────────────────────────────────────────────

    private sealed class BulkLookup
    {
        /// <summary>Building name (trimmed, case-insensitive) -> building id.</summary>
        public Dictionary<string, Guid> Buildings { get; }

        /// <summary>Owner full name (trimmed, case-insensitive) -> owner id.</summary>
        public Dictionary<string, Guid> Owners { get; }

        /// <summary>(building id, flat number) -> apartment id. Flat numbers are unique per building.</summary>
        public Dictionary<(Guid BuildingId, string FlatNumber), Guid> Apartments { get; }

        /// <summary>Vendor name (trimmed, case-insensitive) -> vendor id.</summary>
        public Dictionary<string, Guid> Vendors { get; }

        /// <summary>Equipment name (trimmed, case-insensitive) -> equipment id.</summary>
        public Dictionary<string, Guid> Equipment { get; }

        public BulkLookup(
            Dictionary<string, Guid> buildings,
            Dictionary<string, Guid> owners,
            Dictionary<(Guid, string), Guid> apartments,
            Dictionary<string, Guid> vendors,
            Dictionary<string, Guid> equipment)
        {
            Buildings = buildings;
            Owners = owners;
            Apartments = apartments;
            Vendors = vendors;
            Equipment = equipment;
        }
    }

    private async Task<BulkLookup> BuildLookupAsync(CancellationToken cancellationToken)
    {
        var buildings = await _unitOfWork.BuildingRepository.GetAllAsync();
        var owners = await _unitOfWork.OwnerRepository.GetAllAsync();
        var apartments = await _unitOfWork.ApartmentRepository.GetAllAsync();
        var vendors = await _unitOfWork.VendorRepository.GetAllAsync();
        var equipment = await _unitOfWork.EquipmentRepository.GetAllAsync();

        var buildingMap = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var b in buildings)
        {
            var key = NormalizeName(b.BuildingName);
            if (!string.IsNullOrEmpty(key) && !buildingMap.ContainsKey(key))
            {
                buildingMap[key] = b.Id;
            }
        }

        var ownerMap = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var o in owners)
        {
            var key = NormalizeName(o.FullName);
            if (!string.IsNullOrEmpty(key) && !ownerMap.ContainsKey(key))
            {
                ownerMap[key] = o.Id;
            }
        }

        var apartmentMap = new Dictionary<(Guid, string), Guid>();
        foreach (var a in apartments)
        {
            var flatKey = NormalizeName(a.FlatNumber);
            if (!string.IsNullOrEmpty(flatKey))
            {
                apartmentMap[(a.BuildingId, flatKey)] = a.Id;
            }
        }

        var vendorMap = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var v in vendors)
        {
            var key = NormalizeName(v.Name);
            if (!string.IsNullOrEmpty(key) && !vendorMap.ContainsKey(key))
            {
                vendorMap[key] = v.Id;
            }
        }

        var equipmentMap = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in equipment)
        {
            var key = NormalizeName(e.Name);
            if (!string.IsNullOrEmpty(key) && !equipmentMap.ContainsKey(key))
            {
                equipmentMap[key] = e.Id;
            }
        }

        return new BulkLookup(buildingMap, ownerMap, apartmentMap, vendorMap, equipmentMap);
    }

    private static string NormalizeName(string? value) => value?.Trim().ToLowerInvariant() ?? string.Empty;

    private static Guid ResolveBuilding(List<string> row, Dictionary<string, int> h, BulkLookup lookup, List<string> errors)
    {
        var name = CsvHelper.GetValue(row, h, "BuildingName");
        if (string.IsNullOrWhiteSpace(name))
        {
            errors.Add("BuildingName is required.");
            return Guid.Empty;
        }
        if (lookup.Buildings.TryGetValue(NormalizeName(name), out var id))
        {
            return id;
        }
        errors.Add($"Building '{name}' was not found. The building must be created before it can be referenced.");
        return Guid.Empty;
    }

    private static Guid ResolveOwner(List<string> row, Dictionary<string, int> h, BulkLookup lookup, List<string> errors)
    {
        var name = CsvHelper.GetValue(row, h, "OwnerName");
        if (string.IsNullOrWhiteSpace(name))
        {
            errors.Add("OwnerName is required.");
            return Guid.Empty;
        }
        if (lookup.Owners.TryGetValue(NormalizeName(name), out var id))
        {
            return id;
        }
        errors.Add($"Owner '{name}' was not found. The owner must be created before it can be referenced.");
        return Guid.Empty;
    }

    private static Guid ResolveApartment(List<string> row, Dictionary<string, int> h, BulkLookup lookup, List<string> errors)
    {
        var buildingName = CsvHelper.GetValue(row, h, "BuildingName");
        var flatNumber = CsvHelper.GetValue(row, h, "FlatNumber");
        if (string.IsNullOrWhiteSpace(buildingName) || string.IsNullOrWhiteSpace(flatNumber))
        {
            errors.Add("BuildingName and FlatNumber are required to identify the apartment.");
            return Guid.Empty;
        }
        if (!lookup.Buildings.TryGetValue(NormalizeName(buildingName), out var buildingId))
        {
            errors.Add($"Building '{buildingName}' was not found. The building must be created before it can be referenced.");
            return Guid.Empty;
        }
        if (lookup.Apartments.TryGetValue((buildingId, NormalizeName(flatNumber)), out var apartmentId))
        {
            return apartmentId;
        }
        errors.Add($"Apartment with flat number '{flatNumber}' was not found in building '{buildingName}'.");
        return Guid.Empty;
    }

    private static Guid? ResolveOptionalApartment(List<string> row, Dictionary<string, int> h, BulkLookup lookup, List<string> errors)
    {
        if (CsvHelper.GetValue(row, h, "FlatNumber") is not { } flatNumber || string.IsNullOrWhiteSpace(flatNumber))
        {
            return null;
        }
        return ResolveApartment(row, h, lookup, errors);
    }

    private static Guid? ResolveOptionalVendor(List<string> row, Dictionary<string, int> h, BulkLookup lookup, List<string> errors)
    {
        var name = CsvHelper.GetValue(row, h, "VendorName");
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }
        if (lookup.Vendors.TryGetValue(NormalizeName(name), out var id))
        {
            return id;
        }
        errors.Add($"Vendor '{name}' was not found. The vendor must be created before it can be referenced.");
        return null;
    }

    private static Guid? ResolveOptionalEquipment(List<string> row, Dictionary<string, int> h, BulkLookup lookup, List<string> errors)
    {
        var name = CsvHelper.GetValue(row, h, "EquipmentName");
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }
        if (lookup.Equipment.TryGetValue(NormalizeName(name), out var id))
        {
            return id;
        }
        errors.Add($"Equipment '{name}' was not found. The equipment must be created before it can be referenced.");
        return null;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Typed cell readers
    // ─────────────────────────────────────────────────────────────────────────

    private static string? GetOptional(List<string> row, Dictionary<string, int> h, string header) => CsvHelper.GetValue(row, h, header);

    private static string GetRequired(List<string> row, Dictionary<string, int> h, string header, string label, List<string> errors)
    {
        var value = CsvHelper.GetValue(row, h, header);
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add($"{label} is required.");
        }
        return value ?? string.Empty;
    }

    private static Guid GetGuid(List<string> row, Dictionary<string, int> h, string header, string label, List<string> errors)
    {
        var value = CsvHelper.GetValue(row, h, header);
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add($"{label} is required.");
            return Guid.Empty;
        }
        if (!Guid.TryParse(value, out var guid))
        {
            errors.Add($"{label} '{value}' is not a valid ID.");
            return Guid.Empty;
        }
        return guid;
    }

    private static decimal GetDecimal(List<string> row, Dictionary<string, int> h, string header, string label, List<string> errors)
    {
        var value = CsvHelper.GetValue(row, h, header);
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add($"{label} is required.");
            return 0m;
        }
        if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result))
        {
            errors.Add($"{label} '{value}' is not a valid number.");
            return 0m;
        }
        return result;
    }

    /// <summary>
    /// Reads an optional decimal column: blank cells yield null (no error), matching the
    /// create-API semantics where the field is optional (e.g. Apartment.AreaSqft,
    /// Tenant.SecurityDeposit). Invalid non-blank values still produce a row error.
    /// </summary>
    private static decimal? GetOptionalDecimal(List<string> row, Dictionary<string, int> h, string header, string label, List<string> errors)
    {
        var value = CsvHelper.GetValue(row, h, header);
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result))
        {
            errors.Add($"{label} '{value}' is not a valid number.");
            return null;
        }
        return result;
    }

    private static decimal GetDecimal(List<string> row, Dictionary<string, int> h, string header, string label, decimal defaultValue, List<string> errors)
    {
        var value = CsvHelper.GetValue(row, h, header);
        if (string.IsNullOrWhiteSpace(value))
        {
            return defaultValue;
        }
        if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result))
        {
            errors.Add($"{label} '{value}' is not a valid number.");
            return defaultValue;
        }
        return result;
    }

    private static int GetInt(List<string> row, Dictionary<string, int> h, string header, string label, List<string> errors)
    {
        var value = CsvHelper.GetValue(row, h, header);
        if (string.IsNullOrWhiteSpace(value))
        {
            return 0;
        }
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
        {
            errors.Add($"{label} '{value}' is not a valid whole number.");
            return 0;
        }
        return result;
    }

    private static int? GetInt(List<string> row, Dictionary<string, int> h, string header, string label, int defaultValue, List<string> errors)
    {
        var value = CsvHelper.GetValue(row, h, header);
        if (string.IsNullOrWhiteSpace(value))
        {
            return defaultValue;
        }
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
        {
            errors.Add($"{label} '{value}' is not a valid whole number.");
            return defaultValue;
        }
        return result;
    }

    private static bool GetBool(List<string> row, Dictionary<string, int> h, string header, string label, bool defaultValue, List<string> errors)
    {
        var value = CsvHelper.GetValue(row, h, header);
        if (string.IsNullOrWhiteSpace(value))
        {
            return defaultValue;
        }
        if (bool.TryParse(value, out var result))
        {
            return result;
        }
        if (value is "1" or "0")
        {
            return value == "1";
        }
        errors.Add($"{label} '{value}' is not a valid boolean. Use true/false or 1/0.");
        return defaultValue;
    }

    private static DateTime? GetDate(List<string> row, Dictionary<string, int> h, string header, string label, List<string> errors)
    {
        var value = CsvHelper.GetValue(row, h, header);
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        if (DateTime.TryParseExact(value, new[] { "yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result))
        {
            return result;
        }
        errors.Add($"{label} '{value}' is not a valid date. Format the cell as a Date in Excel or type it as YYYY-MM-DD (e.g. 2026-08-07).");
        return null;
    }

    private static T? GetEnum<T>(List<string> row, Dictionary<string, int> h, string header, string label, List<string> errors) where T : struct, Enum
    {
        var value = CsvHelper.GetValue(row, h, header);
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        if (ReferenceLists.TryMatch(Enum.GetNames<T>(), value, out var canonical))
        {
            return Enum.Parse<T>(canonical);
        }
        errors.Add($"{label} '{value}' is invalid. Valid values: {string.Join(", ", Enum.GetNames<T>())}.");
        return null;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Module helpers
    // ─────────────────────────────────────────────────────────────────────────

    private static string ToModuleString(BulkUploadModule module) => module switch
    {
        BulkUploadModule.Apartments => "apartments",
        BulkUploadModule.Tenants => "tenants",
        BulkUploadModule.Owners => "owners",
        BulkUploadModule.Income => "income",
        BulkUploadModule.Expenses => "expenses",
        BulkUploadModule.Maintenance => "maintenance",
        BulkUploadModule.Equipment => "equipment",
        BulkUploadModule.ChargeHistory => "chargehistory",
        _ => string.Empty
    };

    private static BulkUploadModule? ToModuleEnum(string module) => module.ToLowerInvariant() switch
    {
        "apartments" => BulkUploadModule.Apartments,
        "tenants" => BulkUploadModule.Tenants,
        "owners" => BulkUploadModule.Owners,
        "income" => BulkUploadModule.Income,
        "expenses" => BulkUploadModule.Expenses,
        "maintenance" => BulkUploadModule.Maintenance,
        "equipment" => BulkUploadModule.Equipment,
        "chargehistory" => BulkUploadModule.ChargeHistory,
        _ => null
    };

    private static BulkUploadViewModel ToViewModel(BulkUpload bulkUpload)
    {
        var originalFileUrl = bulkUpload.OriginalFileUrl;
        var matchesOriginal = System.Text.RegularExpressions.Regex.Matches(originalFileUrl, @"https?://", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (matchesOriginal.Count > 1)
        {
            originalFileUrl = originalFileUrl.Substring(0, matchesOriginal[1].Index);
        }

        var processedFileUrl = bulkUpload.ProcessedFileUrl;
        if (!string.IsNullOrEmpty(processedFileUrl))
        {
            var matchesProcessed = System.Text.RegularExpressions.Regex.Matches(processedFileUrl, @"https?://", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (matchesProcessed.Count > 1)
            {
                processedFileUrl = processedFileUrl.Substring(0, matchesProcessed[1].Index);
            }
        }

        return new BulkUploadViewModel
        {
            Id = bulkUpload.Id,
            Module = ToModuleEnum(bulkUpload.Module) ?? BulkUploadModule.Apartments,
            Status = Enum.TryParse<BulkUploadStatus>(bulkUpload.Status, true, out var status) ? status : BulkUploadStatus.Processing,
            OriginalFileUrl = originalFileUrl,
            ProcessedFileUrl = processedFileUrl,
            TotalCount = bulkUpload.TotalCount,
            SuccessCount = bulkUpload.SuccessCount,
            FailedCount = bulkUpload.FailedCount,
            ProgressPercentage = bulkUpload.ProgressPercentage,
            GlobalError = bulkUpload.GlobalError,
            StartedAt = bulkUpload.StartedAt,
            FinishedAt = bulkUpload.FinishedAt,
            CreatedAt = bulkUpload.CreatedAt,
            CreatedBy = bulkUpload.CreatedBy
        };
    }

    private static string ToReadableError(Exception ex)
    {
        var current = ex;
        while (current != null)
        {
            if (current is UserFriendlyException friendly)
            {
                return friendly.Message;
            }

            if (current is AggregateException aggregate)
            {
                foreach (var inner in aggregate.Flatten().InnerExceptions)
                {
                    if (inner is UserFriendlyException innerFriendly)
                    {
                        return innerFriendly.Message;
                    }
                }
            }

            current = current.InnerException;
        }

        return "An unexpected error occurred while processing this row. Please check the values and try again.";
    }

    private static List<string> PadAndAppendStatus(List<string> row, int targetHeaderCount, string status, string error)
    {
        var padded = new List<string>(row);
        while (padded.Count < targetHeaderCount)
        {
            padded.Add(string.Empty);
        }
        padded.Add(status);
        // ClosedXML treats the first apostrophe as Excel's text prefix. Preserve the
        // visible opening quote in messages such as "'Water' is not a valid Expense Head".
        padded.Add(error.StartsWith('\'') ? "'" + error : error);
        return padded;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Templates (headers + sample rows matching the create POST API exactly)
    // ─────────────────────────────────────────────────────────────────────────

    private static List<List<string>> TemplateRows(string module) => module.ToLowerInvariant() switch
    {
        "chargehistory" => BuildTemplate(
            new[] { "BuildingName", "FlatNumber", "ChargeType", "Amount", "EffectiveFrom", "EffectiveTo" },
            new[] { "Grand Plaza Towers", "302", "Rent", "45000", "2026-12-01", "" }),

        "apartments" => BuildTemplate(
            new[] { "BuildingName", "OwnerName", "NestawayId", "FlatNumber", "Floor", "ApartmentType", "AreaSqft", "Bedrooms", "Bathrooms", "HasBalcony", "ParkingSlot", "ExpectedRent", "MaintenanceCharge", "WaterCharge", "Notes", "LeaseStartDate" },
            new[] { "Grand Plaza Towers", "Rahul Verma", "NEST-BULK-001", "999", "9", "3 BHK", "1100", "3", "2", "true", "P-99", "45000", "3000", "500", "Bulk upload sample apartment", "" }),

        "tenants" => BuildTemplate(
            new[] { "BuildingName", "FlatNumber", "FullName", "Phone", "Email", "IdType", "IdNumber", "IdProofAttachmentUrl", "MoveInDate", "LeaseStartDate", "LeaseEndDate", "MonthlyRent", "SecurityDeposit", "EmergencyContactName", "EmergencyContactPhone", "Status", "Notes" },
            new[] { "Grand Plaza Towers", "302", "Bulk Test Tenant", "+91 9000000000", "bulk.tenant@example.com", "Aadhar", "TENANT-BULK-001", "", "2026-09-01", "2026-09-01", "2027-08-31", "45000", "90000", "Emergency Contact", "+91 9000000001", "Active", "Bulk upload sample tenant" }),

        "owners" => BuildTemplate(
            new[] { "FullName", "Phone", "Email", "City", "Address", "IdType", "IdNumber", "BankName", "AccountNumber", "IfscCode", "Status", "Notes" },
            new[] { "Bulk Test Owner", "+91 9000000002", "bulk.owner@example.com", "Mumbai", "1, Test Street", "Aadhar", "OWNER-BULK-001", "HDFC Bank", "88888888888", "HDFC0000999", "Active", "Bulk upload sample owner" }),

        "income" => BuildTemplate(
            new[] { "IncomeEntity", "IncomeType", "Amount", "BuildingName", "FlatNumber", "PaymentDate", "PaymentMethod", "TransactionReference", "Status", "Notes", "AttachmentUrl" },
            new[] { "ApartmentWise", "Rent", "45000", "Grand Plaza Towers", "302", "2026-09-05", "BankTransfer", "TRX-BULK-001", "Paid", "Bulk upload sample income", "" }),

        "expenses" => BuildTemplate(
            new[] { "Category", "ExpenseHead", "SpecificItem", "VendorName", "Nature", "Amount", "Entity", "BuildingName", "FlatNumber", "ExpenseDate", "PaymentMethod", "Status", "Reference", "AttachmentUrl", "Description", "TankerNumber", "TimeOfDelivery", "DeliveryDriverName", "ManagerInAttendance", "LitersFilled" },
            new[] { "Utility", "Electrical Bill", "Common area electricity + Motors", "BESCOM", "Service", "1250.50", "General", "Grand Plaza Towers", "", "2026-08-07", "Cash", "Paid", "REF-BULK-001", "", "Bulk upload sample expense", "", "", "", "", "" }),

        "maintenance" => BuildTemplate(
            new[] { "Title", "Description", "Category", "Priority", "BuildingName", "FlatNumber", "VendorName", "EquipmentName", "Status", "EstimatedCost", "AnnualCost", "ScheduledDate", "StartDate", "RecurrenceFrequency", "ReceiptAttachmentUrl", "Notes" },
            new[] { "Bulk test request", "Bulk upload sample maintenance request", "Plumbing", "High", "Grand Plaza Towers", "302", "Sunil Kumar", "Water Pump Block A", "Open", "1500", "18000", "2026-08-10", "2026-08-10", "Monthly", "", "Bulk upload sample maintenance" }),

        "equipment" => BuildTemplate(
            new[] { "BuildingName", "Name", "Type", "Brand", "Model", "SerialNumber", "InstallDate", "WarrantyExpiryDate", "Status", "Notes", "AttachmentUrl" },
            new[] { "Grand Plaza Towers", "Bulk Test Pump", "Water Motor / Pump", "Kirloskar", "KM-40", "SN-BULK-001", "2026-01-01", "2028-01-01", "Operational", "Bulk upload sample equipment", "" }),

        _ => new List<List<string>>()
    };

    private static List<List<string>> ValidValueRows(string module)
    {
        var columns = new List<(string Header, IEnumerable<string> Values)>();
        void List(string header, IEnumerable<string> values) => columns.Add((header, values));
        void EnumColumn<T>(string header) where T : struct, Enum => List(header, Enum.GetNames<T>());
        switch (module)
        {
            case "chargehistory":
                EnumColumn<ApartmentChargeType>("ChargeType");
                List("EffectiveFrom", new[] { "YYYY-MM-DD (Excel Date cells also accepted)." });
                List("EffectiveTo", new[] { "EffectiveTo empty = still current", "YYYY-MM-DD; on or after EffectiveFrom." });
                break;
            case "apartments":
                List("ApartmentType", ReferenceLists.ApartmentTypes);
                List("LeaseStartDate", new[] { "Optional ARDH lease start: YYYY-MM-DD, today or earlier; empty = no lease start." });
                break;
            case "tenants":
                EnumColumn<OwnerIdType>("IdType");
                EnumColumn<TenantStatus>("Status");
                break;
            case "owners":
                EnumColumn<OwnerIdType>("IdType");
                EnumColumn<OwnerStatus>("Status");
                break;
            case "income":
                EnumColumn<IncomeEntity>("IncomeEntity");
                EnumColumn<IncomeType>("IncomeType");
                EnumColumn<IncomePaymentMethod>("PaymentMethod");
                EnumColumn<IncomeStatus>("Status");
                break;
            case "expenses":
                EnumColumn<ExpenseCategory>("Category");
                List("ExpenseHead", ReferenceLists.ExpenseHeadNames);
                List("SpecificItem", ReferenceLists.ExpenseHeads.SelectMany(head => head.Items).Distinct());
                EnumColumn<ExpenseNature>("Nature");
                EnumColumn<ExpenseEntity>("Entity");
                List("PaymentMethod", ReferenceLists.ExpensePaymentMethods);
                EnumColumn<ExpenseStatus>("Status");
                break;
            case "maintenance":
                List("Category", ReferenceLists.MaintenanceCategories);
                EnumColumn<MaintenancePriority>("Priority");
                EnumColumn<MaintenanceStatus>("Status");
                EnumColumn<MaintenanceRecurrenceFrequency>("RecurrenceFrequency");
                break;
            case "equipment":
                List("Type", ReferenceLists.EquipmentTypes);
                List("Status", ReferenceLists.EquipmentStatuses);
                break;
        }

        var values = columns.Select(column => column.Values.ToList()).ToList();
        var rows = new List<List<string>> { columns.Select(column => column.Header).ToList() };
        for (var i = 0; i < values.Max(column => column.Count); i++)
            rows.Add(values.Select(column => i < column.Count ? column[i] : string.Empty).ToList());

        if (module == "expenses")
        {
            rows.Add(new List<string>());
            rows.Add(new List<string> { "ExpenseHead", "SpecificItem" });
            foreach (var head in ReferenceLists.ExpenseHeads)
                foreach (var item in head.Items)
                    rows.Add(new List<string> { head.Head, item });
        }
        return rows;
    }

    private static List<List<string>> BuildTemplate(string[] headers, string[] sampleRow)
    {
        return new List<List<string>>
        {
            headers.ToList(),
            sampleRow.ToList()
        };
    }
}
