# Main-list column sorting (M1)

The following GET list endpoints and their XLSX exports accept optional `sortBy` and `sortDir` query parameters. Example: `/api/income?page=1&pageSize=10&sortBy=flat&sortDir=asc`. Pass the same parameters to `/api/income/download-xlsx` to export that order across all matching records.

- `sortBy` selects exactly one column from the endpoint's whitelist below. Column and direction inputs match case-insensitively; explicit tenant column IDs override their accessor names.
- `sortDir` is `asc` or `desc`; omitted direction means `asc` when a column is supplied.
- Omitted `sortBy` preserves the original order, including existing ties. A valid `sortDir` alone does not change that order.
- Explicit sorting applies to the full filtered set before paging. Strings compare case-insensitively. Flat and tanker numbers use natural numeric order (`2`, `10`, `101`), including numeric segments in mixed identifiers and numbers of any length.
- Null and empty values appear last in both directions. Equal sort values use the existing default ordering, then the record ID (apartment ID for occupancy/variance). Apartments and tenants have no existing secondary order, so use ID directly. Variance retains month in its default tie order.
- Unknown columns or directions return HTTP 400 using the existing bad-request exception mapping. A column error reads `Cannot sort by 'x'. Allowed: a, b, c.` A direction error includes the same column whitelist and `sortDir allowed: asc, desc.`
- Filters, search semantics, paging limits, response fields, XLSX columns and totals are unchanged. Summary endpoints and the separate income/expense Reports endpoints retain their existing behavior.

## Default order (also used to break explicit-sort ties)

| List | Existing order |
|---|---|
| Income | PaymentDate descending |
| Expenses | ExpenseDate descending |
| Apartments / tenants | Repository enumeration; explicit-sort ties use ID |
| Occupancy | BuildingName, FlatNumber |
| Variance | BuildingName, FlatNumber, Month |
| Water tankers | ExpenseDate, TimeOfDelivery, TankerNumber |

These defaults retain their existing comparisons; natural and case-insensitive comparisons apply to the requested sort column. ID is appended only for explicit sorting, so omitting `sortBy` leaves existing tied rows untouched.

## Endpoint keys and value mappings

### Income

List: `GET /api/income`. Export: `GET /api/income/download-xlsx`.

| sortBy | Backend value |
|---|---|
| `type` | IncomeType (enum name) |
| `amount` | Amount |
| `flat` | Apartment.FlatNumber (natural order) |
| `building` | Building.BuildingName |
| `date` | PaymentDate |
| `method` | PaymentMethod (enum name) |
| `status` | Status (enum name) |

### Expenses

List: `GET /api/expenses`. Export: `GET /api/expenses/download-xlsx`.

| sortBy | Backend value |
|---|---|
| `category` | Category (enum name) |
| `summary` | Description, falling back to SpecificItem; HTML tags/comments removed, entities decoded, whitespace collapsed (table preview) |
| `amount` | Amount |
| `building` | Building.BuildingName |
| `vendor` | Vendor.CompanyName, falling back to Vendor.Name (table display) |
| `date` | ExpenseDate |
| `status` | Status (enum name) |

### Apartments

List: `GET /api/apartments`. Export: `GET /api/apartments/download-xlsx`.

| sortBy | Backend value |
|---|---|
| `flatNumber` | FlatNumber (natural order) |
| `nestawayId` | NestawayId |
| `apartmentType` | ApartmentType |
| `floor` | Floor |
| `currentTenantName` | Current Tenant.FullName |
| `expectedRent` | ExpectedRent |
| `status` | Occupied / Vacant from presence of CurrentTenantId |

### Tenants

List: `GET /api/tenants`. Export: `GET /api/tenants/download-xlsx`.

| sortBy | Backend value |
|---|---|
| `name` | FullName |
| `phone` | Phone |
| `building` | Building.BuildingName (same Unknown Building fallback as list) |
| `flat` | Apartment.FlatNumber (natural order; same Unknown Flat fallback as list) |
| `moveIn` | MoveInDate |
| `rent` | MonthlyRent |
| `status` | Status (enum name) |

### Occupancy

List: `GET /api/occupancy-reports`. Export: `GET /api/occupancy-reports/export`.

| sortBy | Backend value |
|---|---|
| `building` | BuildingName |
| `flat` | FlatNumber |
| `occupiedDuration` | OccupiedDays (numeric duration, rather than formatted months/days) |
| `vacantDuration` | VacantDays (numeric duration, rather than formatted months/days) |
| `occupancyRate` | OccupiedDays / TotalReportDays (zero for a zero-day report) |
| `totalPotentialRent` | TotalPotentialRent |
| `vacancyRentValue` | VacancyRentValue |
| `expectedOccupiedRent` | ExpectedOccupiedRent |
| `receivedRent` | ReceivedRent |
| `variance` | Variance |

### Variance (monthly)

List: `GET /api/occupancy-reports/variance`. Export: `GET /api/occupancy-reports/variance/export`.

| sortBy | Backend value |
|---|---|
| `monthLabel` | Month (chronological date, rather than formatted label) |
| `buildingName` | BuildingName |
| `flatNumber` | FlatNumber (natural order) |
| `occupiedDays` | OccupiedDays |
| `expectedRent` | ExpectedRent |
| `receivedRent` | ReceivedRent |
| `variance` | Variance |

### Water tankers

List: `GET /api/expenses/water-tankers`. Export: `GET /api/expenses/water-tankers/export`.

| sortBy | Backend value |
|---|---|
| `expenseDate` | ExpenseDate |
| `buildingName` | Building.BuildingName |
| `flatNumber` | Apartment.FlatNumber (natural order) (natural order) |
| `tankerNumber` | TankerNumber (natural order) |
| `timeOfDelivery` | TimeOfDelivery |
| `deliveryDriverName` | DeliveryDriverName |
| `managerInAttendance` | ManagerInAttendance |
| `litersFilled` | LitersFilled |
| `amount` | Amount |
| `vendorName` | Vendor.Name |
| `status` | Status (enum name) |
| `reference` | Reference |

## Existing filter differences

Expenses retains its pre-M1 list/export filter contracts: the list accepts `apartmentId` and searches description/head/item/reference; the existing export has no apartment filter and additionally searches building/vendor/flat names. Sorting uses the same keys and comparator on each endpoint's existing filtered set. When those sets match, the XLSX row order matches the list across all pages. Changing those pre-existing filter differences is outside M1.
