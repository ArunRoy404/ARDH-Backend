-- ARDH Round 3 pre-release check - READ-ONLY (SELECT statements only, changes nothing).
-- Run on production BEFORE deploying Round 3 (Batches H-M, R3-B1).
-- Purpose: after Batch K1, saving a flat checks its charge history for overlaps. If production
-- already has overlapping or doubled open ranges, saving that flat would be refused (no data harm).
-- Every section should return NO ROWS, except section D (counts for the record).
SET NOCOUNT ON;

PRINT '=== A. Overlapping charge ranges (same flat + type) - expect no rows ===';
SELECT b.BuildingName, a.flat_number, x.charge_type,
       x.effective_from AS a_from, x.effective_to AS a_to, x.amount AS a_amount,
       y.effective_from AS b_from, y.effective_to AS b_to, y.amount AS b_amount
FROM apartment_charge_history x
JOIN apartment_charge_history y
  ON y.apartment_id = x.apartment_id AND y.charge_type = x.charge_type AND y.id > x.id
 AND x.effective_from <= ISNULL(y.effective_to, '9999-12-31')
 AND y.effective_from <= ISNULL(x.effective_to, '9999-12-31')
JOIN apartments a ON a.id = x.apartment_id
JOIN buildings b ON b.Id = a.building_id
ORDER BY b.BuildingName, a.flat_number, x.charge_type;

PRINT '=== B. More than one open (no end date) range per flat + type - expect no rows ===';
SELECT b.BuildingName, a.flat_number, h.charge_type, COUNT(*) AS open_ranges
FROM apartment_charge_history h
JOIN apartments a ON a.id = h.apartment_id
JOIN buildings b ON b.Id = a.building_id
WHERE h.effective_to IS NULL
GROUP BY b.BuildingName, a.flat_number, h.charge_type
HAVING COUNT(*) > 1;

PRINT '=== C. Ranges ending before they start - expect no rows ===';
SELECT b.BuildingName, a.flat_number, h.charge_type, h.effective_from, h.effective_to
FROM apartment_charge_history h
JOIN apartments a ON a.id = h.apartment_id
JOIN buildings b ON b.Id = a.building_id
WHERE h.effective_to < h.effective_from;

PRINT '=== D. Counts before the release (keep for comparison after) ===';
SELECT
  (SELECT COUNT(*) FROM apartments) AS apartments,
  (SELECT COUNT(*) FROM income_records) AS income_records,
  (SELECT COUNT(*) FROM expense_records) AS expense_records,
  (SELECT COUNT(*) FROM tenants) AS tenants,
  (SELECT COUNT(*) FROM apartment_charge_history) AS charge_history_rows,
  (SELECT COUNT(*) FROM __EFMigrationsHistory) AS migrations_applied;
