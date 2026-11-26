-- ARDH prod diagnostics — READ-ONLY (SELECT statements only, changes nothing).
-- Used for P-05 (stuck "occupied" flats) and P-03 (broken bulk-upload attachments).
-- See docs/tracking/ISSUES.md.
SET NOCOUNT ON;

PRINT '=== 1. P-05: flat 502 (every building) and its current-tenant pointer ===';
SELECT b.BuildingName, a.flat_number,
       ct.full_name AS current_tenant, ct.status AS current_tenant_status,
       ct.lease_start_date, ct.lease_end_date
FROM apartments a
JOIN buildings b ON b.Id = a.building_id
LEFT JOIN tenants ct ON ct.id = a.current_tenant_id
WHERE a.flat_number = '502' AND a.IsDeleted = 0;

PRINT '=== 2. P-05: full tenant history of flat 502 ===';
SELECT b.BuildingName, a.flat_number, t.full_name, t.status,
       t.lease_start_date, t.lease_end_date, t.IsDeleted,
       CASE WHEN t.id = a.current_tenant_id THEN 'YES' ELSE '' END AS is_current_pointer
FROM apartments a
JOIN buildings b ON b.Id = a.building_id
JOIN tenants t ON t.apartment_id = a.id
WHERE a.flat_number = '502' AND a.IsDeleted = 0
ORDER BY b.BuildingName, t.lease_start_date;

PRINT '=== 3. P-05: ALL flats whose current-tenant pointer looks wrong ===';
-- Flagged when the pointed-to tenant is not Active, is deleted, belongs to another flat,
-- or has a lease that already ended / has not started yet.
SELECT b.BuildingName, a.flat_number, ct.full_name AS current_tenant, ct.status,
       ct.lease_start_date, ct.lease_end_date,
       CASE
         WHEN ct.id IS NULL THEN 'points to missing tenant'
         WHEN ct.IsDeleted = 1 THEN 'tenant deleted'
         WHEN ct.apartment_id <> a.id THEN 'tenant belongs to another flat'
         WHEN ct.status <> 'Active' THEN 'tenant not Active'
         WHEN ct.lease_end_date < CAST(GETDATE() AS date) THEN 'lease already ended'
         WHEN ct.lease_start_date > CAST(GETDATE() AS date) THEN 'lease not started yet'
       END AS problem
FROM apartments a
JOIN buildings b ON b.Id = a.building_id
LEFT JOIN tenants ct ON ct.id = a.current_tenant_id
WHERE a.IsDeleted = 0 AND a.current_tenant_id IS NOT NULL
  AND (ct.id IS NULL OR ct.IsDeleted = 1 OR ct.apartment_id <> a.id OR ct.status <> 'Active'
       OR ct.lease_end_date < CAST(GETDATE() AS date)
       OR ct.lease_start_date > CAST(GETDATE() AS date))
ORDER BY b.BuildingName, a.flat_number;

PRINT '=== 4. P-05: flats marked VACANT although an Active tenant lease covers today ===';
SELECT b.BuildingName, a.flat_number, t.full_name, t.lease_start_date, t.lease_end_date
FROM apartments a
JOIN buildings b ON b.Id = a.building_id
JOIN tenants t ON t.apartment_id = a.id AND t.IsDeleted = 0 AND t.status = 'Active'
WHERE a.IsDeleted = 0 AND a.current_tenant_id IS NULL
  AND t.lease_start_date <= CAST(GETDATE() AS date)
  AND (t.lease_end_date IS NULL OR t.lease_end_date >= CAST(GETDATE() AS date))
ORDER BY b.BuildingName, a.flat_number;

PRINT '=== 5. P-03: attachments that are not web links (count per table) ===';
-- A good attachment starts with http(s):// or '/'. Anything else (C:\..., file://, bare names) cannot open.
SELECT 'income_records' AS tbl, COUNT(*) AS broken FROM income_records
  WHERE IsDeleted = 0 AND NULLIF(LTRIM(attachment_url), '') IS NOT NULL AND attachment_url NOT LIKE 'http%' AND attachment_url NOT LIKE '/%'
UNION ALL SELECT 'expense_records', COUNT(*) FROM expense_records
  WHERE IsDeleted = 0 AND NULLIF(LTRIM(attachment_url), '') IS NOT NULL AND attachment_url NOT LIKE 'http%' AND attachment_url NOT LIKE '/%'
UNION ALL SELECT 'equipment', COUNT(*) FROM equipment
  WHERE IsDeleted = 0 AND NULLIF(LTRIM(attachment_url), '') IS NOT NULL AND attachment_url NOT LIKE 'http%' AND attachment_url NOT LIKE '/%'
UNION ALL SELECT 'maintenance_requests', COUNT(*) FROM maintenance_requests
  WHERE IsDeleted = 0 AND NULLIF(LTRIM(receipt_attachment_url), '') IS NOT NULL AND receipt_attachment_url NOT LIKE 'http%' AND receipt_attachment_url NOT LIKE '/%'
UNION ALL SELECT 'tenants', COUNT(*) FROM tenants
  WHERE IsDeleted = 0 AND NULLIF(LTRIM(id_proof_attachment_url), '') IS NOT NULL AND id_proof_attachment_url NOT LIKE 'http%' AND id_proof_attachment_url NOT LIKE '/%';

PRINT '=== 6. P-03: sample of broken attachment values (first 10 per table) ===';
SELECT TOP 10 'income_records' AS tbl, attachment_url FROM income_records
  WHERE IsDeleted = 0 AND NULLIF(LTRIM(attachment_url), '') IS NOT NULL AND attachment_url NOT LIKE 'http%' AND attachment_url NOT LIKE '/%';
SELECT TOP 10 'expense_records' AS tbl, attachment_url FROM expense_records
  WHERE IsDeleted = 0 AND NULLIF(LTRIM(attachment_url), '') IS NOT NULL AND attachment_url NOT LIKE 'http%' AND attachment_url NOT LIKE '/%';
