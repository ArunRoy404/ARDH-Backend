# Apartment dated charge ranges (K1)

Each apartment has independent Rent, Maintenance and Water timelines in the existing
ApartmentChargeHistory table. Existing rows keep their IDs and are editable. No
migration or data backfill is required.

## Rules

- Dates use whole days, with both ends inclusive. EffectiveFrom is required;
  EffectiveTo is optional and must be on or after EffectiveFrom.
- Amount must be zero or greater. Future ranges and gaps are allowed.
- Ranges for the same apartment and charge type cannot overlap. At most one can
  have an empty EffectiveTo (open-ended).
- Adding an open range after an earlier open range closes the earlier one the day
  before the new EffectiveFrom. All proposed dates are checked before saving:
  another conflict rejects the operation without closing the earlier row.
- Editing never automatically closes another range. The edited row is excluded
  from conflict checks, including when its charge type changes.
- A conflict returns HTTP 400 with the flat, charge type, proposed dates/amount,
  conflicting dates/amount, and "Edit or delete that range first."
- Deleting permanently removes that history row and may leave a gap.

## API

All routes require authentication and the existing apartments access rules.
Viewer accounts cannot mutate ranges. As with other apartment GET routes,
charge-history GET is available to any authenticated user. The response omits
null effectiveTo fields under the existing global JSON settings.

| Method | Route | Result |
| --- | --- | --- |
| GET | /api/apartments/{id}/charge-history | Timeline with id, chargeType, amount, effectiveFrom, effectiveTo, isCurrent |
| POST | /api/apartments/{id}/charge-history | Add range; 200 on success |
| PUT | /api/apartments/{id}/charge-history/{rangeId} | Replace type, amount and dates; 200 on success |
| DELETE | /api/apartments/{id}/charge-history/{rangeId} | Permanently delete range; 200 on success |

POST and PUT bodies have the same fields:

    {
      "chargeType": "Rent",
      "amount": 45000,
      "effectiveFrom": "2026-12-01",
      "effectiveTo": null
    }

ChargeType accepts Rent, Maintenance or Water using the API's existing enum
serialization. Invalid fields or overlaps return 400. Missing apartments and
ranges belonging to another apartment return 404.

DELETE requires X-Admin-Password. Missing or incorrect passwords return 400 with
message "Invalid Admin password." A query parameter is not a substitute.
Password validation runs before looking up the range.

Add, edit and delete write activity entries with the flat, type and old/new
dates and amounts. Automatically closing a prior open row is also recorded.

## Flat field synchronization

A range covers today when EffectiveFrom <= today and EffectiveTo is empty or
EffectiveTo >= today. GET uses that condition for isCurrent, including closed
ranges covering today; a future open range is not current. Today uses UTC,
consistent with the existing automatic apartment history path.

Adding or editing a range covering today directly sets ExpectedRent,
MaintenanceCharge or WaterCharge to its amount, without generating another row.
Past/future range writes do not change the flat field. Deleting a range, or editing
it out of today / into another charge type, does not recalculate an unrelated or
previous flat field. There is no scheduled rollover in K1.

On apartment creation, the existing code seeds one open row per charge type,
starting at the creation date. Older migration-generated rows remain an approximate
history from creation, not a reconstruction of past rates. Staff may edit them.

The existing flat form still changes the flat's fields immediately. When an amount
changes, its automatic history path uses these rules:

- No open row: start on the later of apartment.CreatedAt.Date and the day after
  the latest closed end, even when that date is in the future.
- Open row starts today or later: change its amount in place after overlap checks.
- Open row starts before today: close at yesterday and start the replacement
  today. End the replacement the day before the next future range, if present.
- Unchanged amount: no history change.
- A conflicting pre-existing timeline produces a validation error instead of
  creating another overlap. An end of 9999-12-31 cannot be followed by another day.

## Bulk upload

Append-only enum member ChargeHistory maps to the stored module string
chargehistory and the apartments permission. Existing module values are unchanged.
Use the existing bulk upload start, status, processed-file and template endpoints
with module ChargeHistory. Attachments ZIP files are refused.

| Column | Required | Meaning |
| --- | --- | --- |
| BuildingName | Yes | Existing building name |
| FlatNumber | Yes | Existing flat in that building |
| ChargeType | Yes | Rent / Maintenance / Water |
| Amount | Yes | Number >= 0 |
| EffectiveFrom | Yes | YYYY-MM-DD or an Excel Date cell |
| EffectiveTo | No | Inclusive end; empty = open-ended |

The existing strict enum/date parsers and building/flat lookup apply. Each row
uses the create validator and the same service add method as POST. Rows run in
file order; a later open range can close an earlier row from the same file.
Failures are reported per row, with the same overlap message as the API. Invalid
enum names, numeric enum text, bad dates and missing required values are errors.
The template contains one sample row and a Valid values worksheet with charge
types, date format and "EffectiveTo empty = still current".

K1 does not change occupancy calculations, tenant rent history, income or expenses.
