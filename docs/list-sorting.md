# List column sorting (M1 + M2)

The following GET list endpoints and their XLSX exports accept optional `sortBy` and `sortDir` query parameters. Example: `/api/income?page=1&pageSize=10&sortBy=flat&sortDir=asc`. Pass the same parameters to `/api/income/download-xlsx` to export that order across all matching records.

- `sortBy` selects exactly one column from the endpoint's whitelist below. Column and direction inputs match case-insensitively; explicit tenant column IDs override their accessor names.
- `sortDir` is `asc` or `desc`; omitted direction means `asc` when a column is supplied.
- Omitted `sortBy` preserves the original order, including existing ties. A valid `sortDir` alone does not change that order.
- Explicit sorting applies to the full filtered set before paging. Strings compare case-insensitively. Flat and tanker numbers use natural numeric order (`2`, `10`, `101`), including numeric segments in mixed identifiers and numbers of any length.
- Null and empty values appear last in both directions. Equal sort values use the existing default ordering, then the record ID (apartment ID for occupancy/variance). Apartments and tenants have no existing secondary order, so use ID directly. Variance retains month in its default tie order.
- Unknown columns or directions return HTTP 400 using the existing bad-request exception mapping. A column error reads `Cannot sort by 'x'. Allowed: a, b, c.` A direction error includes the same column whitelist and `sortDir allowed: asc, desc.`
- Filters, search semantics, paging limits, response fields, XLSX columns and totals are unchanged. Summary endpoints retain their existing behavior. Reports lists and their separate export contracts are described below.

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


## M2 lists

All M1 sorting rules above also apply here. Explicit frontend `id` overrides `accessorKey` (for example vendors use `company` and `service`, and equipment uses `building`). Selection, actions, attachments and image-only columns are excluded. Related maps that these services already load for search and response mapping are reused; sorting adds no extra lookups to those lists.

| List endpoint | Export endpoint | Existing default / explicit-sort ties |
|---|---|---|
| `GET /api/owners` | `GET /api/owners/download-xlsx` | Repository enumeration / ID |
| `GET /api/vendors` | None | CreatedAt descending, then ID for explicit sorting |
| `GET /api/equipment` | `GET /api/equipment/download-xlsx` | CreatedAt descending, then ID for explicit sorting |
| `GET /api/maintenance` | `GET /api/maintenance/download-xlsx` | CreatedAt descending, then ID for explicit sorting |
| `GET /api/amc-contracts` | None | CreatedAt descending, then ID for explicit sorting |
| `GET /api/users` | None | Repository enumeration / ID |
| `GET /api/reports/income` | `GET /api/reports/export?type=income` | PaymentDate descending, then ID for explicit sorting |
| `GET /api/reports/expenses` | `GET /api/reports/export?type=expenses` | ExpenseDate descending, then ID for explicit sorting |

Omitting `sortBy` never appends ID or changes tied rows. Reports also retains the existing `type=expense` export alias.

### Owners

| sortBy | Backend value |
|---|---|
| `fullName` | FullName |
| `phone` | Phone |
| `email` | Email |
| `city` | City |
| `status` | Status (enum name) |

### Vendors

| sortBy | Backend value |
|---|---|
| `name` | Name |
| `company` | CompanyName |
| `phone` | Phone |
| `service` | VendorType |
| `status` | Status (enum name) |

### Equipment

| sortBy | Backend value |
|---|---|
| `name` | Name |
| `type` | Type |
| `building` | Building.BuildingName, same Unknown Building fallback as list |
| `brand` | Brand |
| `status` | Status |

### Maintenance

| sortBy | Backend value |
|---|---|
| `title` | Title |
| `category` | Category |
| `building` | Building.BuildingName, same Unknown Building fallback as list |
| `flat` | Apartment.FlatNumber (natural order) |
| `priority` | Priority (enum name) |
| `vendor` | Vendor.CompanyName, falling back to Vendor.Name (table display) |
| `status` | Status (enum name) |

### AMC contracts

| sortBy | Backend value |
|---|---|
| `amcCode` | AmcCode |
| `title` | ContractTitle |
| `type` | ContractType (enum name) |
| `equipment` | Equipment.Name, same Unknown Equipment fallback as list |
| `vendor` | Vendor.CompanyName, falling back to Vendor.Name; Unknown Vendor if missing |
| `frequency` | ServiceFrequency (enum name) |
| `amount` | ContractAmount |
| `status` | Status (enum name) |

### Users

| sortBy | Backend value |
|---|---|
| `name` | Name (name/avatar column) |
| `phone` | Phone |
| `email` | Email |
| `city` | Address (frontend city fallback; no separate city field exists) |
| `role` | Role (enum name, consistent with M1 enum sorting) |
| `receiveEmailNotifications` | ReceiveEmailNotifications (boolean) |
| `status` | Active / Inactive from IsActive |

### Reports: income

This endpoint has its own whitelist. It reuses income selectors and XLSX construction without widening the main Income endpoint's whitelist.

| sortBy | Backend value |
|---|---|
| `type` | IncomeType (enum name) |
| `amount` | Amount |
| `tenant` | Tenant.FullName from the lease covering IncomeRecord.PaymentDate (same as TenantName) |
| `building` | Building.BuildingName |
| `flat` | Apartment.FlatNumber (natural order) |
| `date` | PaymentDate |
| `method` | PaymentMethod (enum name) |
| `status` | Status (enum name) |

Tenant sorting loads leases for all filtered flats only when sorting `tenant`. A lease matches when `LeaseStartDate.Date <= PaymentDate.Date` and its end is null or `LeaseEndDate.Date >= PaymentDate.Date`. Overlaps use the latest LeaseStartDate, then lowest tenant Id. Moved-out tenants remain eligible; the global filter excludes soft-deleted tenants. No flat or matching lease yields null, sorted last in both directions. Income list/detail responses now include nullable `tenantName` using this same rule; page mapping loads only that page's leases. XLSX columns remain unchanged; the Reports income export follows the corrected tenant sort when requested.

### Reports: expenses

This endpoint has its own whitelist: `description` replaces the main Expenses screen's `summary` ID. Both use the same plain-text preview selector.

| sortBy | Backend value |
|---|---|
| `category` | Category (enum name) |
| `description` | Description, falling back to SpecificItem; HTML/comments stripped, entities decoded, whitespace collapsed |
| `amount` | Amount |
| `building` | Building.BuildingName |
| `vendor` | Vendor.CompanyName, falling back to Vendor.Name |
| `date` | ExpenseDate |
| `status` | Status (enum name) |

### Combined report export

`GET /api/reports/export?type=combined` keeps the existing merged ledger order (date descending). It ignores both sorting parameters, including invalid values. Income/expenses exports validate their own column whitelists and follow their corresponding list order.
