-- ARDH prod diagnostics, round 3 — READ-ONLY (SELECT statements only, changes nothing).
-- Follows the three tenants seen in flat 502's activity timeline (round 2):
-- Shaik Aadil Thulla Basha (moved in 2026-08-31), Deepak Kumar (moved in 2026-09-21, moved out
-- 2026-11-24 20:26 UTC), Jay prakash (moved in 2026-11-24 20:27 UTC). Today the only tenant row on
-- 502 is named "Deepak Kumar" but was CREATED at 20:27:34 (= the Jay prakash creation).
SET NOCOUNT ON;

PRINT '=== 1. Tenant rows with these names, any flat, incl. deleted ===';
SELECT t.id, t.full_name, a.flat_number, t.status, t.IsDeleted,
       t.lease_start_date, t.lease_end_date, t.created_at, t.updated_at
FROM tenants t LEFT JOIN apartments a ON a.id = t.apartment_id
WHERE t.full_name LIKE '%Deepak%' OR t.full_name LIKE '%Jay%prakash%' OR t.full_name LIKE '%Shaik%'
ORDER BY t.created_at;

PRINT '=== 2. Every activity mentioning these names (oldest first) ===';
SELECT CreatedAt, ActionType, EntityType, EntityId, Description
FROM activities
WHERE Description LIKE '%Deepak%' OR Description LIKE '%Jay%prakash%' OR Description LIKE '%Shaik%'
ORDER BY CreatedAt;

PRINT '=== 3. Every activity on the tenant row now sitting on 502 ===';
SELECT CreatedAt, ActionType, Description
FROM activities
WHERE EntityId = '804336F1-4714-4738-8514-B6639025C035'
ORDER BY CreatedAt;

PRINT '=== 4. Notifications mentioning these names (status changes, updates, deletes) ===';
SELECT CreatedAt, Title, Detail
FROM notifications
WHERE Detail LIKE '%Deepak%' OR Detail LIKE '%Jay%prakash%' OR Detail LIKE '%Shaik%'
ORDER BY CreatedAt;

PRINT '=== 5. Tenant / move-out deleted-history rows still present (all) ===';
SELECT DeletedAt, EntityType, EntityTitle, RestoredAt
FROM deleted_history
WHERE EntityType IN ('Tenant', 'TenantMoveOutRecord')
ORDER BY DeletedAt;
