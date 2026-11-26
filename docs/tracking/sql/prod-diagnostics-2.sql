-- ARDH prod diagnostics, round 2 — READ-ONLY (SELECT statements only, changes nothing).
-- Round 1 showed: flat 502 has a single Active tenant and no stuck pointers anywhere;
-- no attachments with local paths. This round looks wider (deleted rows, timelines, URL hosts).
-- See docs/tracking/ISSUES.md (P-05, P-03).
SET NOCOUNT ON;

PRINT '=== A. P-05: every apartment row ever numbered like 502, INCLUDING deleted ===';
SELECT b.BuildingName, b.IsDeleted AS building_deleted, a.id, a.flat_number, a.IsDeleted AS apt_deleted,
       a.created_at, a.current_tenant_id
FROM apartments a JOIN buildings b ON b.Id = a.building_id
WHERE a.flat_number LIKE '%502%'
ORDER BY a.created_at;

PRINT '=== B. P-05: every tenant ever linked to any of those apartments (incl. deleted) ===';
SELECT a.flat_number, a.IsDeleted AS apt_deleted, t.full_name, t.status, t.IsDeleted AS tenant_deleted,
       t.lease_start_date, t.lease_end_date, t.created_at
FROM tenants t JOIN apartments a ON a.id = t.apartment_id
WHERE a.flat_number LIKE '%502%'
ORDER BY t.created_at;

PRINT '=== C. P-05: move-out records for those apartments ===';
SELECT a.flat_number, m.move_out_date, m.created_at, t.full_name, t.status AS tenant_status_now
FROM tenant_move_out_records m
JOIN apartments a ON a.id = m.apartment_id
LEFT JOIN tenants t ON t.id = m.tenant_id
WHERE a.flat_number LIKE '%502%'
ORDER BY m.created_at;

PRINT '=== D. P-05: activity timeline mentioning 502 (newest 40) ===';
SELECT TOP 40 CreatedAt, ActionType, EntityType, Description
FROM activities
WHERE Description LIKE '%502%'
ORDER BY CreatedAt DESC;

PRINT '=== E. P-05: deleted/restored history for tenants, apartments, move-outs (newest 30) ===';
SELECT TOP 30 DeletedAt, EntityType, EntityTitle, RestoredAt
FROM deleted_history
WHERE EntityType IN ('Tenant', 'Apartment', 'TenantMoveOutRecord')
ORDER BY DeletedAt DESC;

PRINT '=== F. P-05: all move-outs in the last 60 days (any flat) ===';
SELECT b.BuildingName, a.flat_number, m.move_out_date, m.created_at, t.full_name,
       t.status AS tenant_status_now,
       CASE WHEN a.current_tenant_id IS NULL THEN 'vacant' ELSE 'occupied' END AS flat_now
FROM tenant_move_out_records m
JOIN apartments a ON a.id = m.apartment_id
JOIN buildings b ON b.Id = a.building_id
LEFT JOIN tenants t ON t.id = m.tenant_id
WHERE m.created_at >= DATEADD(day, -60, GETDATE())
ORDER BY m.created_at DESC;

PRINT '=== G. P-03: attachment URL prefixes (host part) per table, incl. deleted rows ===';
-- Shows WHERE attachments point (e.g. https://api.ardh.co.in/..., http://localhost..., drive links).
SELECT tbl, prefix, COUNT(*) AS n, SUM(CAST(IsDeleted AS int)) AS deleted_rows FROM (
  SELECT 'income_records' AS tbl, IsDeleted, LEFT(attachment_url, CASE WHEN CHARINDEX('/', attachment_url, 9) > 0 THEN CHARINDEX('/', attachment_url, 9) ELSE 40 END) AS prefix
    FROM income_records WHERE NULLIF(LTRIM(attachment_url), '') IS NOT NULL
  UNION ALL SELECT 'expense_records', IsDeleted, LEFT(attachment_url, CASE WHEN CHARINDEX('/', attachment_url, 9) > 0 THEN CHARINDEX('/', attachment_url, 9) ELSE 40 END)
    FROM expense_records WHERE NULLIF(LTRIM(attachment_url), '') IS NOT NULL
  UNION ALL SELECT 'equipment', IsDeleted, LEFT(attachment_url, CASE WHEN CHARINDEX('/', attachment_url, 9) > 0 THEN CHARINDEX('/', attachment_url, 9) ELSE 40 END)
    FROM equipment WHERE NULLIF(LTRIM(attachment_url), '') IS NOT NULL
  UNION ALL SELECT 'maintenance_requests', IsDeleted, LEFT(receipt_attachment_url, CASE WHEN CHARINDEX('/', receipt_attachment_url, 9) > 0 THEN CHARINDEX('/', receipt_attachment_url, 9) ELSE 40 END)
    FROM maintenance_requests WHERE NULLIF(LTRIM(receipt_attachment_url), '') IS NOT NULL
  UNION ALL SELECT 'tenants', IsDeleted, LEFT(id_proof_attachment_url, CASE WHEN CHARINDEX('/', id_proof_attachment_url, 9) > 0 THEN CHARINDEX('/', id_proof_attachment_url, 9) ELSE 40 END)
    FROM tenants WHERE NULLIF(LTRIM(id_proof_attachment_url), '') IS NOT NULL
) x
GROUP BY tbl, prefix
ORDER BY tbl, n DESC;

PRINT '=== H. P-03: 15 most recent expense + income attachment values (full) ===';
SELECT TOP 15 'expense' AS tbl, created_at, IsDeleted, attachment_url FROM expense_records
  WHERE NULLIF(LTRIM(attachment_url), '') IS NOT NULL ORDER BY created_at DESC;
SELECT TOP 15 'income' AS tbl, created_at, IsDeleted, attachment_url FROM income_records
  WHERE NULLIF(LTRIM(attachment_url), '') IS NOT NULL ORDER BY created_at DESC;

PRINT '=== I. P-03: bulk upload history ===';
SELECT module, status, total_count, success_count, failed_count, created_at, LEFT(global_error, 120) AS global_error
FROM bulk_uploads
ORDER BY created_at DESC;
