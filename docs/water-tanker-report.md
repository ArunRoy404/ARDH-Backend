# Water tanker report

A delivery is a non-deleted expense with the exact reference-list pair `Supplemental Water Supply` / `Water Tanker`. All expense statuses are included. This report is read-only and does not change expense entry or bulk upload.

## Filters and ordering

`fromDate` and `toDate` are required (`YYYY-MM-DD`). The full To day is included, even when an expense contains a time component. Missing dates or `fromDate > toDate` return 400. The maximum To date is `9999-12-30` (the next day is used as the exclusive upper bound). Future dates are allowed.

Optional `buildingId` selects one building; omitted or empty GUID means all buildings. Rows sort by `ExpenseDate`, then `TimeOfDelivery`, then `TankerNumber`, ascending. Deleted buildings, flats or vendors have null display names; delivery rows are retained.

## Endpoints and access

All endpoints require authentication and use the existing Expenses permissions: GET reads are open to signed-in users.

- `GET /api/expenses/water-tankers?fromDate&toDate&buildingId&page=1&pageSize=10` returns a paginated list (`items`, `totalCount`, `page`, `pageSize`). Page is at least 1; pageSize is clamped to 1–100.
- `GET /api/expenses/water-tankers/summary?fromDate&toDate&buildingId` returns `deliveryCount`, `totalLiters` (null litres count as zero), `totalAmount`, across all matching rows.
- `GET /api/expenses/water-tankers/export?fromDate&toDate&buildingId` downloads `water_tanker_report.xlsx`, across all matching rows in the same order.

## Row fields

`expenseId`, `expenseDate`, `buildingId`, `buildingName`, `apartmentId`, `flatNumber`, `tankerNumber`, `timeOfDelivery`, `deliveryDriverName`, `managerInAttendance`, `litersFilled`, `amount`, `vendorId`, `vendorName`, `status`, `paymentMethod`, `reference`.

## XLSX columns

`ExpenseDate`, `BuildingName`, `FlatNumber`, `TankerNumber`, `TimeOfDelivery`, `DeliveryDriverName`, `ManagerInAttendance`, `LitersFilled`, `Amount`, `VendorName`, `Status`, `PaymentMethod`, `Reference`.

Expense dates use `yyyy-MM-dd`; delivery times use `yyyy-MM-dd HH:mm`; amounts use two decimal places. Nulls become empty cells. One final row contains `TOTAL (n deliveries)` in column 1, total litres in column 8 and total amount in column 9; all other cells are empty. Empty reports contain the header only, without a totals row.
