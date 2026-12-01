// These lists must match the frontend lists; a future version will move them into database tables.
using CleanArchitecture.Shared.Domain.Enums;

namespace CleanArchitecture.Application.Common.ReferenceData;

public static class ReferenceLists
{
    public sealed record ExpenseHeadDefinition(string Head, ExpenseCategory? Category, IReadOnlyList<string> Items);

    public static IReadOnlyList<ExpenseHeadDefinition> ExpenseHeads { get; } = Array.AsReadOnly(new[]
    {
        new ExpenseHeadDefinition("Electrical Bill", ExpenseCategory.Utility, Array.AsReadOnly(new[] { "Common area electricity + Motors", "3BHK electricity", "Lift electricity" })),
        new ExpenseHeadDefinition("Sweet Water Bill", ExpenseCategory.Utility, Array.AsReadOnly(new[] { "Municipality/Water Board Bill" })),
        new ExpenseHeadDefinition("Supplemental Water Supply", ExpenseCategory.Utility, Array.AsReadOnly(new[] { "Water Tanker" })),
        new ExpenseHeadDefinition("WiFi Bill", ExpenseCategory.Utility, Array.AsReadOnly(new[] { "Internet Subscription", "Router/Device Replacement", "Installation Charges" })),
        new ExpenseHeadDefinition("Electrical Works", ExpenseCategory.Utility, Array.AsReadOnly(new[] { "Wiring Repair", "Switch/Socket Replacement", "DB/Panel Work", "Light/Fan Fitting" })),
        new ExpenseHeadDefinition("Plumbing Works", ExpenseCategory.Utility, Array.AsReadOnly(new[] { "Pipe Leakage Repair", "Tap/Mixer Replacement", "Drainage Blockage", "Bathroom/Kitchen Plumbing" })),
        new ExpenseHeadDefinition("Carpenter Works", ExpenseCategory.Utility, Array.AsReadOnly(new[] { "Door Repair", "Lock/Handle Replacement", "Cabinet/Woodwork Repair" })),
        new ExpenseHeadDefinition("Painting Works", ExpenseCategory.Utility, Array.AsReadOnly(new[] { "Common Area Painting", "Flat Repainting", "Touch-up Work" })),
        new ExpenseHeadDefinition("Cleaning Works", ExpenseCategory.Utility, Array.AsReadOnly(new[] { "Daily Cleaning", "Deep Cleaning" })),
        new ExpenseHeadDefinition("Gardening Works", ExpenseCategory.Utility, Array.AsReadOnly(new[] { "Plant Maintenance", "Soil/Manure Purchase", "Gardener Charges" })),
        new ExpenseHeadDefinition("Trash Collection", ExpenseCategory.Utility, Array.AsReadOnly(new[] { "Monthly Garbage Collection", "Extra Waste Disposal" })),
        new ExpenseHeadDefinition("Generator Diesel", ExpenseCategory.Utility, Array.AsReadOnly(new[] { "Diesel Purchase", "Diesel Transport Charges" })),
        new ExpenseHeadDefinition("General Building Maintenance", ExpenseCategory.Utility, Array.AsReadOnly(new[] { "Minor Repair", "Common Area Repair" })),
        new ExpenseHeadDefinition("Watchman Salary", ExpenseCategory.Operational, Array.AsReadOnly(new[] { "Monthly Salary", "Bonus/Incentive", "Advance/Payment Adjustment" })),
        new ExpenseHeadDefinition("Manager Salary", ExpenseCategory.Operational, Array.AsReadOnly(new[] { "Monthly Salary", "Bonus/Incentive" })),
        new ExpenseHeadDefinition("Charity", ExpenseCategory.Operational, Array.AsReadOnly(new[] { "Donation", "Community Support" })),
        new ExpenseHeadDefinition("Other", null, Array.AsReadOnly(new[] { "Bank Charges", "Stationery/Printing", "Miscellaneous Admin Expense", "Guest Related Office Tea/Coffee", "Emergency Maintenance", "Unclassified Repair" })),
        new ExpenseHeadDefinition("Elevator Maintenance", ExpenseCategory.Maintenance, Array.AsReadOnly(new[] { "AMC Charges", "Spare Parts", "Emergency Repair", "Inspection/Certification", "Motor Related", "Motor Rewinding", "Lift Cabin Related", "Shaft Related" })),
        new ExpenseHeadDefinition("CCTV Maintenance", ExpenseCategory.Maintenance, Array.AsReadOnly(new[] { "Camera Repair", "DVR/NVR Repair", "Hard Disk Replacement", "Cable/Power Adapter Replacement" })),
        new ExpenseHeadDefinition("Bore Water to Sump Motor", ExpenseCategory.Maintenance, Array.AsReadOnly(new[] { "Motor Related", "Motor Rewinding", "Starter/Capacitor Replacement", "Sensor Related" })),
        new ExpenseHeadDefinition("Sweet Water Motor", ExpenseCategory.Maintenance, Array.AsReadOnly(new[] { "Motor Repair" })),
        new ExpenseHeadDefinition("Sweet Water to Overhead Motor", ExpenseCategory.Maintenance, Array.AsReadOnly(new[] { "Motor Rewinding", "Pump Replacement", "Float Switch/Sensor Repair" })),
        new ExpenseHeadDefinition("Borewater to Overhead Motor", ExpenseCategory.Maintenance, Array.AsReadOnly(new[] { "Motor Repair", "Motor Rewinding", "Cleaning/Service", "Pipe/Valve Replacement" })),
        new ExpenseHeadDefinition("Inverter", ExpenseCategory.Maintenance, Array.AsReadOnly(new[] { "AMC / Service", "Battery Replacement", "Inverter Repair", "Wiring/Service Charges" })),
        new ExpenseHeadDefinition("Stabiliser", ExpenseCategory.Maintenance, Array.AsReadOnly(new[] { "Stabiliser Repair", "Replacement", "Servicing" })),
        new ExpenseHeadDefinition("Generator", ExpenseCategory.Maintenance, Array.AsReadOnly(new[] { "AMC/Service", "Spare Parts", "Battery Replacement", "Oil/Filter Change" })),
        new ExpenseHeadDefinition("Water Automation System", ExpenseCategory.Maintenance, Array.AsReadOnly(new[] { "Sensor Replacement", "Controller Repair", "Wiring/Relay Repair", "AMC/Service" })),
        new ExpenseHeadDefinition("Income Tax", ExpenseCategory.Tax, Array.AsReadOnly(new[] { "Advance Tax", "Tax Filing/Professional Fee", "Penalty/Interest" })),
        new ExpenseHeadDefinition("Building Maintenance", ExpenseCategory.Capital, Array.AsReadOnly(new[] { "Civil Related", "Electrical Related", "Plumbing Related", "Elevator Related" })),
        new ExpenseHeadDefinition("Addition of Equipment", ExpenseCategory.Capital, Array.AsReadOnly(new[] { "New CCTV Camera", "New Motor/Pump", "New Inverter/Battery", "New Generator Equipment", "New Automation Device", "New Electrical Panel", "New Furniture/Fixture" })),
    });

    public static IReadOnlyList<string> ExpensePaymentMethods { get; } = Array.AsReadOnly(new[]
    {
        "Cash", "BankTransfer", "UPI", "Cheque", "Card", "Online"
    });

    public static IReadOnlyList<string> ApartmentTypes { get; } = Array.AsReadOnly(new[]
    {
        "1 BHK", "2 BHK", "3 BHK", "4 BHK", "Penthouse", "Studio"
    });

    public static IReadOnlyList<string> MaintenanceCategories { get; } = Array.AsReadOnly(new[]
    {
        "Plumbing", "Electrical", "Elevator Service", "Civil", "Carpentry", "Painting", "Cleaning & Gardening", "Trash Collection", "CCTV & Security", "Water Motor / Pump", "Internet & Networking", "Automation", "Pest Control", "Other"
    });

    public static IReadOnlyList<string> EquipmentTypes { get; } = Array.AsReadOnly(new[]
    {
        "Plumbing", "Electrical", "Elevator Service", "Civil", "Carpentry", "Painting", "Cleaning & Gardening", "Trash Collection", "CCTV & Security", "Water Motor / Pump", "Internet & Networking", "Automation", "Pest Control", "Other"
    });

    public static IReadOnlyList<string> EquipmentStatuses { get; } = Array.AsReadOnly(new[]
    {
        "Operational", "UnderMaintenance", "OutOfService", "Decommissioned"
    });

    public static IReadOnlyList<string> ExpenseHeadNames { get; } =
        Array.AsReadOnly(ExpenseHeads.Select(x => x.Head).ToArray());

    private static string Normalize(string? value) => new string((value ?? string.Empty)
        .Where(c => !char.IsWhiteSpace(c) && c != '-' && c != '_').ToArray()).ToUpperInvariant();

    public static bool TryMatch(IEnumerable<string> list, string? input, out string canonical)
    {
        canonical = string.Empty;
        var normalized = Normalize(input);
        if (normalized.Length == 0) return false;
        var match = list.FirstOrDefault(value => Normalize(value) == normalized);
        if (match == null) return false;
        canonical = match;
        return true;
    }

    public static ExpenseHeadDefinition? FindExpenseHead(string? input) =>
        TryMatch(ExpenseHeadNames, input, out var head) ? ExpenseHeads.First(x => x.Head == head) : null;

    // Call only on request paths. Legacy entities and recurring maintenance are intentionally untouched.
    public static string Canonical(IEnumerable<string> list, string? input) =>
        TryMatch(list, input, out var canonical) ? canonical : input?.Trim() ?? string.Empty;

    public static string InvalidValue(string? input, string field, IEnumerable<string> choices) =>
        $"'{input}' is not a valid {field}. Choose one of: {string.Join(", ", choices)}.";
}
