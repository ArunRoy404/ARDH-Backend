using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Domain.Constants;
using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Shared.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CleanArchitecture.Application.Services;

/// <summary>
/// A background service that runs every hour to handle system reminders:
/// 1. Recurring maintenance rollover - auto-creates the next cycle once a completed recurring
///    request's interval has elapsed (bounded: each completed request is only ever evaluated
///    until its successor exists, via NextCycleGenerated).
/// 2. Maintenance due transition - flips an Open recurring request to Pending once its StartDate
///    arrives (whether just auto-created above, or a manually created recurring request coming
///    due for the first time), firing a one-time in-app notification.
/// 3. AMC contract and tenant lease expiry - one in-app notification per contract / lease cycle,
///    starting ReminderDefaults.InAppExpiryNoticeDays before the end date.
/// 4. Email summaries (R3-08) - once the daily send time (IST) has passed, one short summary email
///    per module (Maintenance, AMC, Lease) per user, repeated every N days while items remain.
///    Rules come from the admin-managed reminder settings (Admins vs Other users), or
///    ReminderDefaults when nothing is saved. Sends are gated by User.ReceiveEmailNotifications and
///    the same module-permission matching used for in-app notifications (see HasPermissionForType).
/// </summary>
public class ReminderBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<ReminderBackgroundService> logger) : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly ILogger<ReminderBackgroundService> _logger = logger;

    // Run every hour: the email step only sends once the configured send time has passed, and the
    // per-user "last summary" log keeps it to one email per module per N days, so the send time no
    // longer drifts with app restarts.
    private readonly TimeSpan _checkInterval = TimeSpan.FromHours(1);

    // EmailReminderLog types for the per-module summaries (EntityId = Guid.Empty). The older
    // per-item types (PendingMaintenance, AmcExpiry, LeaseExpiry) are no longer written.
    private static readonly Dictionary<ReminderType, string> SummaryLogTypes = new()
    {
        [ReminderType.Maintenance] = "MaintenanceSummary",
        [ReminderType.Amc] = "AmcSummary",
        [ReminderType.Lease] = "LeaseSummary",
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ReminderBackgroundService started. Interval: {Interval}", _checkInterval);

        // Optional: wait a few seconds before the first run so the app can start up fully
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessRemindersAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while processing background reminders.");
            }

            // Wait until next cycle
            await Task.Delay(_checkInterval, stoppingToken);
        }
    }

    private async Task ProcessRemindersAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting reminder scan at {Time}", DateTime.UtcNow);

        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
        var mailService = scope.ServiceProvider.GetRequiredService<IMailService>();

        var allUsers = await unitOfWork.UserRepository.GetAllAsync(x => x.IsActive);

        // Order matters: a freshly auto-created next-cycle row's StartDate is already <= today by
        // construction, so running the due-transition step right after lets it flip Open -> Pending
        // in the SAME tick instead of waiting a full extra day; the Pending digest then picks it up
        // immediately too.
        await ProcessRecurringMaintenanceRolloverAsync(unitOfWork, cancellationToken);
        await ProcessMaintenanceDueTransitionAsync(unitOfWork, notificationService, cancellationToken);
        await ProcessAmcExpiryNotificationsAsync(unitOfWork, notificationService, cancellationToken);
        await ProcessLeaseExpiryNotificationsAsync(unitOfWork, notificationService, cancellationToken);
        await ProcessEmailSummariesAsync(unitOfWork, mailService, allUsers, cancellationToken);

        _logger.LogInformation("Completed reminder scan at {Time}", DateTime.UtcNow);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Recurring maintenance: auto-create the next cycle once a completed recurring request's
    // interval has elapsed.
    // ─────────────────────────────────────────────────────────────────────────
    private async Task ProcessRecurringMaintenanceRolloverAsync(IUnitOfWork unitOfWork, CancellationToken cancellationToken)
    {
        // Bounded by NextCycleGenerated: once a completed row's successor exists (or is created
        // below), it's excluded from every future scan forever - instead of re-scanning the whole
        // historical chain of completed cycles every day.
        var recurringRequests = await unitOfWork.MaintenanceRequestRepository.GetAllAsync(
            x => x.Status == MaintenanceStatus.Complete && x.RecurrenceFrequency != null && !x.NextCycleGenerated);

        foreach (var request in recurringRequests)
        {
            var nextDate = MaintenanceRecurrenceHelper.GetNextOccurrence(
                request.LastCompletedDate ?? request.StartDate, request.RecurrenceFrequency);

            if (!nextDate.HasValue || nextDate.Value.Date > DateTime.UtcNow.Date)
            {
                continue;
            }

            var title = request.Title.Trim();
            var duplicateExists = await unitOfWork.MaintenanceRequestRepository.AnyAsync(
                x => x.Title == title &&
                     x.BuildingId == request.BuildingId &&
                     x.EquipmentId == request.EquipmentId &&
                     (x.Status == MaintenanceStatus.Open || x.Status == MaintenanceStatus.InProgress || x.Status == MaintenanceStatus.Pending));

            if (!duplicateExists)
            {
                var newRequest = new MaintenanceRequest
                {
                    Id = Guid.NewGuid(),
                    Title = title,
                    Description = request.Description,
                    Category = request.Category,
                    Priority = request.Priority,
                    Status = MaintenanceStatus.Open,
                    VendorId = request.VendorId,
                    EquipmentId = request.EquipmentId,
                    BuildingId = request.BuildingId,
                    ApartmentId = request.ApartmentId,
                    EstimatedCost = request.EstimatedCost,
                    AnnualCost = request.AnnualCost,
                    ScheduledDate = nextDate,
                    StartDate = nextDate,
                    RecurrenceFrequency = request.RecurrenceFrequency,
                    Notes = "Auto-generated from recurring maintenance schedule.",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    CreatedBy = Guid.Empty, // System generated
                };

                await unitOfWork.MaintenanceRequestRepository.AddAsync(newRequest);
            }

            // Mark the completed row handled either way - if an active descendant already exists
            // (e.g. a prior run created it but crashed before this flag was saved), this
            // predecessor's job is done and it must never be re-evaluated again.
            request.NextCycleGenerated = true;
            unitOfWork.MaintenanceRequestRepository.Update(request);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Flip Open recurring requests to Pending once their StartDate arrives - covers both rows
    // just auto-created above and any manually created recurring request reaching its first due
    // date. Fires a one-time in-app notification for the transition (naturally idempotent: once
    // flipped, the row is no longer Open and won't be picked up again). The daily email reminder
    // summary is handled by ProcessEmailSummariesAsync below.
    // ─────────────────────────────────────────────────────────────────────────
    private async Task ProcessMaintenanceDueTransitionAsync(
        IUnitOfWork unitOfWork,
        INotificationService notificationService,
        CancellationToken cancellationToken)
    {
        var today = DateTime.UtcNow.Date;
        var dueRequests = await unitOfWork.MaintenanceRequestRepository.GetAllAsync(
            x => x.Status == MaintenanceStatus.Open &&
                 x.RecurrenceFrequency != null &&
                 x.StartDate.HasValue &&
                 x.StartDate.Value.Date <= today);

        foreach (var request in dueRequests)
        {
            request.Status = MaintenanceStatus.Pending;
            request.UpdatedAt = DateTime.UtcNow;

            if (request.EquipmentId.HasValue)
            {
                var equipment = await unitOfWork.EquipmentRepository.FirstOrDefaultAsync(x => x.Id == request.EquipmentId.Value);
                if (equipment != null)
                {
                    equipment.Status = "UnderMaintenance";
                    equipment.UpdatedAt = DateTime.UtcNow;
                    unitOfWork.EquipmentRepository.Update(equipment);
                }
            }

            unitOfWork.MaintenanceRequestRepository.Update(request);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            await notificationService.CreateNotificationInternal(
                "operations",
                $"Maintenance Due: {request.Title}",
                $"'{request.Title}' has come due and is now pending action.",
                cancellationToken);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // AMC contract expiry in-app notification (InAppExpiryNoticeDays before). The title embeds the
    // contract's AmcCode (unique) and current EndDate, so a renewal (new EndDate) produces a
    // different title and fires again - unlike a plain title match, which would suppress the alert
    // forever after the first fire even across renewals. Emails: see ProcessEmailSummariesAsync.
    // ─────────────────────────────────────────────────────────────────────────
    private static async Task ProcessAmcExpiryNotificationsAsync(
        IUnitOfWork unitOfWork,
        INotificationService notificationService,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var threshold = now.AddDays(ReminderDefaults.InAppExpiryNoticeDays);

        var contracts = await unitOfWork.AmcContractRepository.GetAllAsync(
            x => x.Status != AmcStatus.Cancelled &&
                 x.Status != AmcStatus.Expired &&
                 x.EndDate > now &&
                 x.EndDate <= threshold);

        foreach (var contract in contracts)
        {
            var title = $"AMC Expiring: {contract.ContractTitle} ({contract.AmcCode}) - due {contract.EndDate:yyyy-MM-dd}";
            var detail = $"AMC contract '{contract.ContractTitle}' ({contract.AmcCode}) expires on {contract.EndDate:yyyy-MM-dd}.";

            var exists = await unitOfWork.NotificationRepository.AnyAsync(x => x.Type == "operations" && x.Title == title);
            if (!exists)
            {
                await notificationService.CreateNotificationInternal("operations", title, detail, cancellationToken);
            }
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Tenant lease expiry in-app notification (InAppExpiryNoticeDays before; 7 days before R3-08).
    // Same renewal-safe title as AMC above (embeds the flat number and current LeaseEndDate).
    // ─────────────────────────────────────────────────────────────────────────
    private static async Task ProcessLeaseExpiryNotificationsAsync(
        IUnitOfWork unitOfWork,
        INotificationService notificationService,
        CancellationToken cancellationToken)
    {
        var today = DateTime.UtcNow.Date;
        var thresholdDate = today.AddDays(ReminderDefaults.InAppExpiryNoticeDays);

        var activeTenants = await unitOfWork.TenantRepository.GetAllAsync(
            x => x.Status == TenantStatus.Active &&
                 x.LeaseEndDate.HasValue &&
                 x.LeaseEndDate.Value.Date >= today &&
                 x.LeaseEndDate.Value.Date <= thresholdDate);

        foreach (var tenant in activeTenants)
        {
            var leaseEndDateStr = tenant.LeaseEndDate?.ToString("yyyy-MM-dd") ?? string.Empty;
            var apartment = tenant.ApartmentId != Guid.Empty
                ? await unitOfWork.ApartmentRepository.FirstOrDefaultAsync(x => x.Id == tenant.ApartmentId)
                : null;
            var flatLabel = apartment?.FlatNumber ?? "Unknown Flat";
            var title = $"Lease Expiring: {tenant.FullName} - Flat {flatLabel} - due {leaseEndDateStr}";
            var detail = $"Lease for {tenant.FullName} is expiring on {leaseEndDateStr}. Flat: {flatLabel}.";

            var exists = await unitOfWork.NotificationRepository.AnyAsync(x => x.Type == "properties" && x.Title == title);
            if (!exists)
            {
                await notificationService.CreateNotificationInternal("properties", title, detail, cancellationToken);
            }
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Email summaries: one short email per module per user (a count + a link, no item list),
    // sent once the daily send time (IST) has passed and only if that user's last summary for the
    // module is at least RepeatEveryDays old (by IST date). Nothing is sent when the count is 0.
    // ─────────────────────────────────────────────────────────────────────────
    private async Task ProcessEmailSummariesAsync(
        IUnitOfWork unitOfWork,
        IMailService mailService,
        List<User> allUsers,
        CancellationToken cancellationToken)
    {
        var settings = await ReminderSettingsService.LoadEffective(unitOfWork);
        var nowUtc = DateTime.UtcNow;
        var businessNow = ReminderDefaults.ToBusinessTime(nowUtc);
        if (businessNow.TimeOfDay < settings.SendTime)
        {
            return;
        }

        var recipients = allUsers
            .Where(u => u.ReceiveEmailNotifications && !string.IsNullOrWhiteSpace(u.Email))
            .ToList();
        if (recipients.Count == 0)
        {
            return;
        }

        // Last summary sent per (log type, user). RepeatEveryDays is capped at MaxDays, so older
        // log rows can never block a send.
        var logCutoff = nowUtc.AddDays(-(ReminderDefaults.MaxDays + 1));
        var summaryLogTypes = SummaryLogTypes.Values.ToList();
        var logs = await unitOfWork.EmailReminderLogRepository.GetAllAsync(
            x => summaryLogTypes.Contains(x.ReminderType) && x.SentAt >= logCutoff);
        var lastSent = logs
            .GroupBy(x => (x.ReminderType, x.UserId))
            .ToDictionary(g => g.Key, g => g.Max(x => x.SentAt));

        // Load the data once for the widest lead time in use; each rule filters it by its own.
        var maxLead = settings.Rules.Values.Max(r => r.StartDaysBefore ?? 0);
        var amcWindowEnd = nowUtc.AddDays(maxLead);
        var todayUtc = nowUtc.Date;
        var leaseWindowEnd = todayUtc.AddDays(maxLead);

        var pendingMaintenanceCount = await unitOfWork.MaintenanceRequestRepository.CountAsync(
            x => x.Status == MaintenanceStatus.Pending);
        var amcEndDates = (await unitOfWork.AmcContractRepository.GetAllAsync(
                x => x.Status != AmcStatus.Cancelled &&
                     x.Status != AmcStatus.Expired &&
                     x.EndDate > nowUtc &&
                     x.EndDate <= amcWindowEnd))
            .Select(x => x.EndDate)
            .ToList();
        var leaseEndDates = (await unitOfWork.TenantRepository.GetAllAsync(
                x => x.Status == TenantStatus.Active &&
                     x.LeaseEndDate.HasValue &&
                     x.LeaseEndDate.Value.Date >= todayUtc &&
                     x.LeaseEndDate.Value.Date <= leaseWindowEnd))
            .Select(x => x.LeaseEndDate!.Value.Date)
            .ToList();

        var setting = await unitOfWork.SettingRepository.FirstOrDefaultAsync(x => true);

        foreach (var user in recipients)
        {
            var audience = user.Role == UserRole.admin ? ReminderAudience.Admins : ReminderAudience.Others;

            foreach (var type in Enum.GetValues<ReminderType>())
            {
                var rule = settings.For(audience, type);
                var module = type == ReminderType.Lease ? "properties" : "operations";
                if (!rule.Enabled || !HasPermissionForType(user, module))
                {
                    continue;
                }

                var logType = SummaryLogTypes[type];
                if (lastSent.TryGetValue((logType, user.Id), out var lastSentAt) &&
                    (businessNow.Date - ReminderDefaults.ToBusinessTime(lastSentAt).Date).Days < rule.RepeatEveryDays)
                {
                    continue;
                }

                var leadDays = rule.StartDaysBefore ?? 0;
                var summary = type switch
                {
                    ReminderType.Maintenance => BuildMaintenanceSummary(pendingMaintenanceCount),
                    ReminderType.Amc => BuildAmcSummary(amcEndDates.Where(d => d <= nowUtc.AddDays(leadDays)).ToList(), leadDays),
                    _ => BuildLeaseSummary(leaseEndDates.Where(d => d <= todayUtc.AddDays(leadDays)).ToList(), leadDays),
                };
                if (summary == null)
                {
                    continue;
                }

                var (subject, heading, message, path, linkText) = summary.Value;
                var bodyContent = $@"
                    <h2 style=""margin:0 0 8px;color:#111827;font-size:20px;"">{heading}</h2>
                    <p style=""margin:0 0 20px;color:#4b5563;font-size:14px;line-height:1.6;"">Hello {WebUtility.HtmlEncode(user.Name)},</p>
                    <p style=""margin:0 0 20px;color:#4b5563;font-size:14px;line-height:1.6;"">{message}</p>
                    <p style=""margin:0 0 24px;""><a href=""{EmailTemplateBuilder.WebsiteUrl}{path}"" style=""display:inline-block;padding:10px 18px;background:#4f46e5;color:#ffffff;border-radius:8px;font-size:14px;font-weight:600;text-decoration:none;"">{linkText}</a></p>
                    <p style=""margin:0;color:#9ca3af;font-size:12px;line-height:1.6;"">This reminder repeats every {rule.RepeatEveryDays} day{Plural(rule.RepeatEveryDays)} while items remain. Admins can change this in Settings &rarr; Email Reminders.</p>";
                var htmlMessage = EmailTemplateBuilder.Build(setting?.Icon, setting?.CompanyName, bodyContent);

                try
                {
                    await mailService.SendEmailAsync(user.Email, subject, htmlMessage);
                    await LogEmailSentAsync(unitOfWork, logType, Guid.Empty, user.Id);
                    await unitOfWork.SaveChangesAsync(cancellationToken);
                }
                catch (InvalidOperationException ex) when (ex.Message is MailService.NotConfigured or MailService.UnreadablePassword)
                {
                    // Every send would fail the same way; stop until the next tick instead of
                    // logging one warning per user and module every hour.
                    _logger.LogWarning("Email summaries skipped: {Reason}", ex.Message);
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to send {Type} email summary to {Email}", logType, user.Email);
                }
            }
        }
    }

    private static (string Subject, string Heading, string Message, string Path, string LinkText)? BuildMaintenanceSummary(int count) =>
        count == 0 ? null : (
            $"Pending maintenance: {count} request{Plural(count)} awaiting action",
            "Pending Maintenance",
            $"{count} maintenance request{Plural(count)} {(count == 1 ? "is" : "are")} pending action.",
            "maintenance",
            "View maintenance");

    private static (string Subject, string Heading, string Message, string Path, string LinkText)? BuildAmcSummary(List<DateTime> endDates, int leadDays) =>
        endDates.Count == 0 ? null : (
            $"AMC contracts expiring: {endDates.Count} within {leadDays} days",
            "AMC Contracts Expiring",
            $"{endDates.Count} AMC contract{Plural(endDates.Count)} {(endDates.Count == 1 ? "expires" : "expire")} within the next {leadDays} days. The earliest expires on {endDates.Min():dd MMM yyyy}.",
            "amc-contracts",
            "View AMC contracts");

    private static (string Subject, string Heading, string Message, string Path, string LinkText)? BuildLeaseSummary(List<DateTime> endDates, int leadDays) =>
        endDates.Count == 0 ? null : (
            $"Leases ending: {endDates.Count} within {leadDays} days",
            "Tenant Leases Ending",
            $"{endDates.Count} tenant lease{Plural(endDates.Count)} {(endDates.Count == 1 ? "ends" : "end")} within the next {leadDays} days. The earliest ends on {endDates.Min():dd MMM yyyy}.",
            "tenants",
            "View tenants");

    private static string Plural(int count) => count == 1 ? "" : "s";

    private static bool HasPermissionForType(User user, string type)
    {
        var isAdminRole = user.Role == UserRole.admin;
        var permissionsList = (user.Permissions ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Trim().ToLowerInvariant())
            .ToList();

        var hasAdminPermission = isAdminRole || permissionsList.Contains("admin");
        if (hasAdminPermission) return true;

        return type.ToLowerInvariant() switch
        {
            "operations" => permissionsList.Contains("vendors") || permissionsList.Contains("equipment") ||
                             permissionsList.Contains("amc_contracts") || permissionsList.Contains("maintenance"),
            "finance" => permissionsList.Contains("income") || permissionsList.Contains("reports") ||
                         permissionsList.Contains("expenses"),
            "properties" => permissionsList.Contains("buildings") || permissionsList.Contains("owners") ||
                             permissionsList.Contains("apartments") || permissionsList.Contains("tenants"),
            "admin" => false,
            _ => permissionsList.Contains("dashboard")
        };
    }

    private static async Task LogEmailSentAsync(IUnitOfWork unitOfWork, string reminderType, Guid entityId, Guid userId)
    {
        var log = new EmailReminderLog
        {
            Id = Guid.NewGuid(),
            ReminderType = reminderType,
            EntityId = entityId,
            UserId = userId,
            SentAt = DateTime.UtcNow
        };
        await unitOfWork.EmailReminderLogRepository.AddAsync(log);
    }
}
