# Batch 2 — Backend review (Claude)

_Date: 2026-11-27 · Branch `roy` · Commits reviewed: `412003e` (code), `dd84ddd` (docs + Postman) · Codex report: [BATCH-2-backend-codex.md](BATCH-2-backend-codex.md)_

## Verdict: **PASSED** — no changes requested

## Code review against the spec
| Item | Result |
|---|---|
| A1 controller | `apartmentId` added after `buildingId` on list, summary and export; passed through; XML summaries updated. |
| A2 service | Both filters applied together (mismatch → empty, no error). One income query with every agreed rule (not deleted, flat match, Paid/Partial, clamped window, no security deposit); grouped into Rent vs. Maintenance/WaterCharge/Others; rounded like existing figures. Existing occupancy/rent logic untouched. |
| A3 view models | `ReceivedRent`, `OtherReceived` on items; `TotalReceivedRent`, `TotalOtherReceived` on summary. |
| A4 export | Two columns appended at the end, `F2`. |
| A5 docs + Postman | `docs/occupancy-report.md` documents the filter and rules; Postman: 3 disabled `apartmentId` params; JSON validated. |
| Scope / build | Only the listed files changed; no migrations. Build: 0 errors, warnings unchanged (34 before/after). |

## Acceptance tests (local API + local DB; test rows tagged `B2T`, removed afterwards)
Test flat with 7 income records: Paid Rent 1000 · Partial Rent 500 · Paid WaterCharge 200 · Paid SecurityDeposit 5000 · Pending Rent 700 · deleted Paid Rent 300 · Paid Rent outside the range 400.

| Check | Result |
|---|---|
| ReceivedRent = 1500 (only Paid + Partial rent) | ✅ |
| OtherReceived = 200 (water charge only) | ✅ |
| Summary totals 1500 / 200 | ✅ |
| Export: header + 1 data row, `ReceivedRent`/`OtherReceived` headers, values 1500.00 / 200.00 | ✅ (first run mis-counted rows because the sheet XML uses prefixed `<x:row>` tags — test-script issue; re-checked: 2 rows) |
| `apartmentId` → list totalCount 1, summary ApartmentCount 1 | ✅ |
| Flat + a different building → empty list, count 0 | ✅ |
| No `apartmentId` → all 18 flats of the building; test flat shows the same received figures | ✅ |
| Existing figures identical between filtered and unfiltered rows | ✅ |

## Codex's "noticed" items
- `NU1903` warnings for AutoMapper 12.0.1 (known vulnerability advisory) — pre-existing; added to cleanup/maintenance list.
- Postman saved example responses don't show the new fields — out of A5 scope; acceptable.
