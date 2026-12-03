-- TEST SERVER ONLY. Dummy data for an EMPTY ArdhDb; run through deploy/dokploy/test-seed.sh,
-- which passes ADMIN_EMAIL, USER_HASH (bcrypt of the login password), PANEL_HASH
-- (bcrypt of the delete password) and DOC_BASE (<BaseURL>/document/). Attachments point at
-- DOC_BASE + 'seed-*.pdf'; test-seed.sh then creates a small dummy PDF for each of them. Dates are relative to today so the data stays current.
-- Enum columns hold the C# enum names (EF HasConversion<string>); list values match ReferenceLists.
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF EXISTS (SELECT 1 FROM users)
    THROW 50000, 'users is not empty: test-seed.sql only runs on an empty database.', 1;

DECLARE @now datetime2 = SYSUTCDATETIME();
DECLARE @today date = CAST(@now AS date);
DECLARE @m0 date = DATEFROMPARTS(YEAR(@today), MONTH(@today), 1);   -- first day of this month
DECLARE @since datetime2 = DATEADD(month, -12, @m0);                 -- when buildings/flats were "added"
DECLARE @admin uniqueidentifier = NEWID();
DECLARE @doc nvarchar(500) = N'$(DOC_BASE)';                         -- <BaseURL>/document/

BEGIN TRANSACTION;

-- Logins (Permissions are filled with role defaults when the api restarts) --------------
INSERT INTO users (Id, Name, Email, Phone, PasswordHash, Role, IsActive, IsDeleted, receive_email_notifications, CreatedAt, UpdatedAt)
VALUES
 (@admin,  N'Test Admin',      N'$(ADMIN_EMAIL)',        N'9000000000', N'$(USER_HASH)', N'admin',            1, 0, 0, @now, @now),
 (NEWID(), N'Test Manager',    N'manager@example.com',   N'9000000010', N'$(USER_HASH)', N'property_manager', 1, 0, 0, @now, @now),
 (NEWID(), N'Test Accountant', N'accounts@example.com',  N'9000000020', N'$(USER_HASH)', N'accountant',       1, 0, 0, @now, @now),
 (NEWID(), N'Test Viewer',     N'viewer@example.com',    N'9000000030', N'$(USER_HASH)', N'viewer',           1, 0, 0, @now, @now);

-- SMTP is left empty on purpose (defaults).
INSERT INTO settings (Id, CompanyName, CompanyEmail, Phone, Address, AdminPassword, Fav, Icon, UpdatedAt)
VALUES (NEWID(), N'ARDH (test)', N'$(ADMIN_EMAIL)', N'9000000000', N'Test address, Bengaluru', N'$(PANEL_HASH)', N'', N'', @now);

-- Buildings ---------------------------------------------------------------------------
CREATE TABLE #b (code varchar(4) PRIMARY KEY, id uniqueidentifier NOT NULL DEFAULT NEWID(),
                 name nvarchar(255), address nvarchar(255), floors int, parking nvarchar(255));
INSERT INTO #b (code, name, address, floors, parking) VALUES
 ('B1', N'Green Park Residency', N'12 MG Road, Indiranagar', 4, N'Basement, 8 covered slots'),
 ('B2', N'Lake View Towers',     N'45 Lake Road, Whitefield', 3, N'Open parking, 6 slots');

INSERT INTO buildings (Id, BuildingName, Address, City, State, Country, TotalFloors, Description, GoogleMapLink, ImageUrl, ParkingDetails, Status, IsDeleted, CreatedAt, UpdatedAt, CreatedBy)
SELECT id, name, address, N'Bengaluru', N'Karnataka', N'India', floors, N'Dummy building for testing.', N'', N'', parking, N'active', 0, @since, @since, @admin
FROM #b;

-- Owners ------------------------------------------------------------------------------
CREATE TABLE #o (code varchar(4) PRIMARY KEY, id uniqueidentifier NOT NULL DEFAULT NEWID(),
                 name nvarchar(255), phone nvarchar(50), email nvarchar(255), id_type nvarchar(50), id_number nvarchar(100),
                 bank nvarchar(255), account nvarchar(100), ifsc nvarchar(50), status nvarchar(50));
INSERT INTO #o (code, name, phone, email, id_type, id_number, bank, account, ifsc, status) VALUES
 ('O1', N'Ravi Kumar',   N'9000000101', N'owner1@example.com', N'Aadhar',   N'0000 0000 0101', N'State Bank of India', N'00000000000101', N'SBIN0000001', N'Active'),
 ('O2', N'Priya Sharma', N'9000000102', N'owner2@example.com', N'PanCard',  N'TESTP0102A',     N'HDFC Bank',           N'00000000000102', N'HDFC0000001', N'Active'),
 ('O3', N'Arjun Mehta',  N'9000000103', N'owner3@example.com', N'Passport', N'T0000103',       N'ICICI Bank',          N'00000000000103', N'ICIC0000001', N'Active'),
 ('O4', N'Sneha Reddy',  N'9000000104', N'owner4@example.com', N'Aadhar',   N'0000 0000 0104', N'Axis Bank',           N'00000000000104', N'UTIB0000001', N'Active'),
 ('O5', N'Vikram Iyer',  N'9000000105', N'owner5@example.com', N'PanCard',  N'TESTP0105B',     N'Canara Bank',         N'00000000000105', N'CNRB0000001', N'Active'),
 ('O6', N'Lakshmi Rao',  N'9000000106', N'owner6@example.com', N'Aadhar',   N'0000 0000 0106', N'Bank of Baroda',      N'00000000000106', N'BARB0000001', N'Pending');

INSERT INTO owners (id, full_name, phone, email, id_type, id_number, address, city, bank_name, account_number, ifsc_code, status, notes, IsDeleted, created_at, updated_at, created_by)
SELECT id, name, phone, email, id_type, id_number, N'Dummy address', N'Bengaluru', bank, account, ifsc, status, 'Test owner', 0, @since, @since, @admin
FROM #o;

-- Flats (flat 101 / 102 / 201 / 301 exist in both buildings, to test exact flat filters) --
CREATE TABLE #a (code varchar(5) PRIMARY KEY, id uniqueidentifier NOT NULL DEFAULT NEWID(),
                 b varchar(4), o varchar(4), flat nvarchar(20), floor int, type nvarchar(50), area decimal(10,2),
                 bed int, bath int, balcony bit, parking nvarchar(50), rent decimal(12,2), maint decimal(12,2), water decimal(12,2));
INSERT INTO #a (code, b, o, flat, floor, type, area, bed, bath, balcony, parking, rent, maint, water) VALUES
 ('G101', 'B1', 'O1', N'101', 1, N'2 BHK',     1100, 2, 2, 1, N'P-01', 25000, 2500,  500),
 ('G102', 'B1', 'O1', N'102', 1, N'1 BHK',      650, 1, 1, 0, N'P-02', 15000, 1500,  300),
 ('G201', 'B1', 'O2', N'201', 2, N'3 BHK',     1550, 3, 3, 1, N'P-03', 35000, 3500,  700),
 ('G202', 'B1', 'O2', N'202', 2, N'2 BHK',     1100, 2, 2, 1, N'P-04', 26000, 2500,  500),
 ('G301', 'B1', 'O3', N'301', 3, N'2 BHK',     1150, 2, 2, 1, N'P-05', 27000, 2500,  500),
 ('G401', 'B1', 'O3', N'401', 4, N'Penthouse', 2400, 4, 4, 1, N'P-06', 60000, 5000, 1000),
 ('L101', 'B2', 'O4', N'101', 1, N'Studio',     450, 1, 1, 0, N'L-01', 12000, 1200,  300),
 ('L102', 'B2', 'O4', N'102', 1, N'2 BHK',     1050, 2, 2, 1, N'L-02', 24000, 2400,  500),
 ('L201', 'B2', 'O5', N'201', 2, N'3 BHK',     1500, 3, 2, 1, N'L-03', 34000, 3400,  700),
 ('L301', 'B2', 'O5', N'301', 3, N'4 BHK',     2000, 4, 3, 1, N'L-04', 45000, 4500,  900);

INSERT INTO apartments (id, building_id, owner_id, flat_number, floor, apartment_type, area_sqft, bedrooms, bathrooms, has_balcony, parking_slot,
                        expected_rent, maintenance_charge, water_charge, nestaway_id, notes, current_tenant_id, IsDeleted, created_at, updated_at, created_by)
SELECT a.id, b.id, o.id, a.flat, a.floor, a.type, a.area, a.bed, a.bath, a.balcony, a.parking,
       a.rent, a.maint, a.water, 'NW-TEST-' + a.code, NULL, NULL, 0, @since, @since, @admin
FROM #a a JOIN #b b ON b.code = a.b JOIN #o o ON o.code = a.o;

INSERT INTO apartment_charge_history (id, apartment_id, charge_type, amount, effective_from, effective_to, created_at)
SELECT NEWID(), a.id, c.charge_type, CASE c.charge_type WHEN 'Rent' THEN a.rent WHEN 'Maintenance' THEN a.maint ELSE a.water END,
       CAST(@since AS date), NULL, @since
FROM #a a CROSS JOIN (VALUES (N'Rent'), (N'Maintenance'), (N'Water')) c(charge_type);

-- Tenants: 7 active, 1 moved out (flat G202 now vacant); G401 and L301 never let -----------
-- n = lease started n months ago; leases run 11 months, so L201's ends this month.
CREATE TABLE #t (code varchar(4) PRIMARY KEY, id uniqueidentifier NOT NULL DEFAULT NEWID(), a varchar(5), name nvarchar(255),
                 phone nvarchar(50), id_type nvarchar(50), n int, rent decimal(12,2), deposit decimal(12,2), pm nvarchar(100),
                 lease_start date NULL, lease_end date NULL, move_out date NULL);
INSERT INTO #t (code, a, name, phone, id_type, n, rent, deposit, pm) VALUES
 ('T1', 'G101', N'Rahul Verma',  N'9000000201', N'Aadhar',   9, 25000, 50000, N'TransferFromNestaway'),
 ('T2', 'G102', N'Ananya Das',   N'9000000202', N'PanCard',  7, 15000, 30000, N'DirectFromTenant'),
 ('T3', 'G201', N'Karthik Nair', N'9000000203', N'Aadhar',   5, 35000, 70000, N'BankTransfer'),
 ('T4', 'G301', N'Meera Joshi',  N'9000000204', N'Passport', 3, 27000, 54000, N'TransferFromNestaway'),
 ('T5', 'L101', N'Imran Khan',   N'9000000205', N'Aadhar',   6, 12000, 24000, N'Cash'),
 ('T6', 'L102', N'Divya Menon',  N'9000000206', N'PanCard',  8, 24000, 48000, N'DirectFromTenant'),
 ('T7', 'L201', N'Suresh Pillai',N'9000000207', N'Aadhar',  10, 34000, 68000, N'BankTransfer'),
 ('T8', 'G202', N'Neha Gupta',   N'9000000208', N'Aadhar',  12, 26000, 52000, N'TransferFromNestaway');
UPDATE #t SET lease_start = DATEADD(month, -n, @m0);
UPDATE #t SET lease_end = DATEADD(day, -1, DATEADD(month, 11, lease_start));
UPDATE #t SET move_out = DATEADD(day, 14, DATEADD(month, -2, @m0)) WHERE code = 'T8';

INSERT INTO tenants (id, building_id, apartment_id, full_name, phone, email, id_type, id_number, id_proof_attachment_url,
                     move_in_date, lease_start_date, lease_end_date, monthly_rent, security_deposit,
                     emergency_contact_name, emergency_contact_phone, status, notes, IsDeleted, created_at, updated_at, created_by)
SELECT t.id, b.id, a.id, t.name, t.phone, 'tenant' + SUBSTRING(t.code, 2, 1) + '@example.com', t.id_type, 'TEST-ID-' + t.code, @doc + N'seed-id-proof-' + LOWER(t.code) + N'.pdf',
       t.lease_start, t.lease_start, t.lease_end, t.rent, t.deposit,
       N'Emergency contact ' + t.code, N'9000000300', CASE WHEN t.move_out IS NULL THEN N'Active' ELSE N'MovedOut' END,
       N'Dummy tenant', 0, CAST(t.lease_start AS datetime2), CAST(COALESCE(t.move_out, t.lease_start) AS datetime2), @admin
FROM #t t JOIN #a a ON a.code = t.a JOIN #b b ON b.code = a.b;

INSERT INTO tenant_rent_history (id, tenant_id, monthly_rent, effective_from, effective_to, created_at)
SELECT NEWID(), id, rent, lease_start, move_out, CAST(lease_start AS datetime2) FROM #t;

UPDATE ap SET current_tenant_id = t.id, updated_at = CAST(t.lease_start AS datetime2)
FROM apartments ap JOIN #a a ON a.id = ap.id JOIN #t t ON t.a = a.code
WHERE t.move_out IS NULL;

INSERT INTO tenant_move_out_records (id, tenant_id, apartment_id, move_out_date, refund_amount, damage_amount, pending_rent,
                                     handover_note, id_number, processed_by, created_at, updated_at, created_by)
SELECT NEWID(), t.id, a.id, t.move_out, 47000, 5000, 0, N'Keys returned. Wall touch-up deducted from deposit.',
       'TEST-ID-' + t.code, @admin, CAST(t.move_out AS datetime2), CAST(t.move_out AS datetime2), @admin
FROM #t t JOIN #a a ON a.code = t.a
WHERE t.move_out IS NOT NULL;

-- Vendors -----------------------------------------------------------------------------
CREATE TABLE #v (code varchar(4) PRIMARY KEY, id uniqueidentifier NOT NULL DEFAULT NEWID(),
                 name nvarchar(255), company nvarchar(255), type nvarchar(100), status nvarchar(50));
INSERT INTO #v (code, name, company, type, status) VALUES
 ('V1', N'Manoj Sharma',  N'Sharma Plumbing Services',   N'Plumbing',          N'Active'),
 ('V2', N'Anil Kumar',    N'Bright Spark Electricals',   N'Electrical',        N'Active'),
 ('V3', N'Deepa Rao',     N'LiftCare Elevators Pvt Ltd', N'Elevator Service',  N'Active'),
 ('V4', N'Farhan Ali',    N'SecureEye CCTV',             N'CCTV & Security',   N'Active'),
 ('V5', N'Gopal Krishna', N'PowerGen Services',          N'Water Motor / Pump',N'Active'),
 ('V6', N'Sunita Bose',   N'CleanPro Pest Control',      N'Pest Control',      N'Inactive');

INSERT INTO vendors (id, name, company_name, phone, email, address, gst_number, vendor_type, status, notes, IsDeleted, created_at, updated_at, created_by)
SELECT id, name, company, N'90000004' + RIGHT('0' + SUBSTRING(code, 2, 2), 2), LOWER(code) + N'.vendor@example.com',
       N'Dummy vendor address, Bengaluru', N'29TEST0000' + code + N'1Z5', type, status, N'Dummy vendor', 0, @since, @since, @admin
FROM #v;

-- Equipment ---------------------------------------------------------------------------
CREATE TABLE #e (code varchar(4) PRIMARY KEY, id uniqueidentifier NOT NULL DEFAULT NEWID(), b varchar(4),
                 name nvarchar(255), type nvarchar(100), brand nvarchar(255), model nvarchar(255),
                 installed date, warranty date NULL, status nvarchar(50));
INSERT INTO #e (code, b, name, type, brand, model, installed, warranty, status) VALUES
 ('E1', 'B1', N'Passenger Lift',            N'Elevator Service',   N'Otis',       N'Gen2 Life',   DATEADD(year, -4, @m0), DATEADD(year, -2, @m0), N'Operational'),
 ('E2', 'B1', N'Diesel Generator 62.5 kVA', N'Electrical',         N'Kirloskar',  N'KG1-62.5',    DATEADD(year, -3, @m0), DATEADD(year, -1, @m0), N'Operational'),
 ('E3', 'B1', N'Borewell Pump',             N'Water Motor / Pump', N'Crompton',   N'BW-1.5HP',    DATEADD(year, -2, @m0), DATEADD(month, 2, @m0), N'UnderMaintenance'),
 ('E4', 'B2', N'CCTV System (8 cameras)',   N'CCTV & Security',    N'Hikvision',  N'DS-7608',     DATEADD(year, -1, @m0), DATEADD(year, 1, @m0),  N'Operational'),
 ('E5', 'B2', N'Passenger Lift',            N'Elevator Service',   N'Kone',       N'MonoSpace',   DATEADD(year, -5, @m0), NULL,                   N'Operational'),
 ('E6', 'B2', N'Inverter 5 kVA',            N'Electrical',         N'Luminous',   N'Cruze 5kVA',  DATEADD(month, -8, @m0), DATEADD(month, 16, @m0), N'Operational');

INSERT INTO equipment (id, building_id, name, type, brand, model, serial_number, install_date, warranty_expiry_date, status, notes, attachment_url, IsDeleted, created_at, updated_at, created_by)
SELECT e.id, b.id, e.name, e.type, e.brand, e.model, N'SN-TEST-' + e.code, e.installed, e.warranty, e.status, N'Dummy equipment', @doc + N'seed-equipment-' + LOWER(e.code) + N'.pdf', 0, @since, @since, @admin
FROM #e e JOIN #b b ON b.code = e.b;

-- AMC contracts: active, expiring in 20 days, expired last month, active monthly ------------
INSERT INTO amc_contracts (id, amc_code, contract_number, contract_title, equipment_id, vendor_id, contract_type, start_date, end_date,
                           contract_amount, payment_terms, service_frequency, coverage_details, exclusions, document_link, status, remarks,
                           IsDeleted, created_at, updated_at, created_by)
SELECT NEWID(), x.amc_code, x.contract_number, x.title, e.id, v.id, x.contract_type, x.start_date, x.end_date,
       x.amount, x.terms, x.frequency, N'Parts and labour for routine servicing.', N'Damage from misuse; civil work.', @doc + N'seed-amc-' + LOWER(x.amc_code) + N'.pdf', x.status, N'Dummy contract',
       0, CAST(x.start_date AS datetime2), CAST(x.start_date AS datetime2), @admin
FROM (VALUES
 ('AMC-T001', 'LC/TEST/001', N'Lift AMC - Green Park',      'E1', 'V3', N'Comprehensive',            DATEADD(month, -6, @m0),  DATEADD(day, -1, DATEADD(month, 6, @m0)), 48000, N'BankTransfer',    N'Quarterly',  N'Active'),
 ('AMC-T002', 'LC/TEST/002', N'Lift AMC - Lake View',       'E5', 'V3', N'NonComprehensive',         DATEADD(day, 20 - 365, @today), DATEADD(day, 20, @today),          36000, N'Cheque',          N'Quarterly',  N'Expiring'),
 ('AMC-T003', 'SE/TEST/003', N'CCTV preventive maintenance','E4', 'V4', N'PreventativeMaintenance',  DATEADD(month, -13, @m0), DATEADD(day, -1, DATEADD(month, -1, @m0)), 12000, N'UpiDigitalTransfer', N'HalfYearly', N'Expired'),
 ('AMC-T004', 'PG/TEST/004', N'Generator O&M',              'E2', 'V5', N'OperationsAndMaintenance', DATEADD(month, -2, @m0),  DATEADD(day, -1, DATEADD(month, 10, @m0)), 24000, N'MonthlyPostpaid', N'Monthly',    N'Active')
) x(amc_code, contract_number, title, e, v, contract_type, start_date, end_date, amount, terms, frequency, status)
JOIN #e e ON e.code = x.e JOIN #v v ON v.code = x.v;

-- Maintenance -------------------------------------------------------------------------
INSERT INTO maintenance_requests (id, building_id, apartment_id, equipment_id, vendor_id, title, description, category, priority, status,
                                  scheduled_date, start_date, last_completed_date, estimated_cost, annual_cost, recurrence_frequency,
                                  next_cycle_generated, notes, receipt_attachment_url, IsDeleted, created_at, updated_at, created_by)
SELECT NEWID(), b.id, a.id, e.id, v.id, x.title, x.descr, x.category, x.priority, x.status,
       x.scheduled, x.started, x.completed, x.est, x.annual, x.freq, x.gen, NULL,
       CASE WHEN x.status = N'Complete' THEN @doc + N'seed-maintenance-receipt-' + LOWER(x.b) + N'-' + CONVERT(char(8), x.scheduled, 112) + N'.pdf' END, 0,
       CAST(COALESCE(x.started, DATEADD(day, -3, @today)) AS datetime2), @now, @admin
FROM (VALUES
 ('B1', 'G201', NULL, 'V1', N'Kitchen tap leaking',        N'Tenant reports a steady drip from the kitchen mixer.', N'Plumbing',          N'High',     N'Open',       DATEADD(day, 2, @today),  NULL,                    NULL,                    1500,  0,     NULL,        0),
 ('B1', NULL, 'E3', 'V5', N'Borewell pump not starting',   N'Pump trips on start; starter suspected.',              N'Water Motor / Pump', N'Critical', N'InProgress', DATEADD(day, -2, @today), DATEADD(day, -2, @today), NULL,                    8000,  0,     NULL,        0),
 ('B1', NULL, 'E1', 'V3', N'Monthly lift inspection',      N'Routine monthly inspection under AMC.',               N'Elevator Service',  N'Medium',   N'Complete',   DATEADD(month, -1, @m0),  DATEADD(month, -1, @m0),  DATEADD(day, 2, DATEADD(month, -1, @m0)), 0, 0,  N'Monthly',  1),
 ('B1', NULL, 'E1', 'V3', N'Monthly lift inspection',      N'Routine monthly inspection under AMC.',               N'Elevator Service',  N'Medium',   N'Open',       DATEADD(day, 9, @m0),     NULL,                    NULL,                    0,     0,     N'Monthly',  0),
 ('B2', NULL, NULL, NULL, N'Common area repainting',       N'Stairwell and lobby walls need repainting.',          N'Painting',          N'Low',      N'Pending',    DATEADD(month, 1, @m0),   NULL,                    NULL,                    25000, 0,     NULL,        0),
 ('B2', 'L102', NULL, 'V2', N'Bathroom switch sparking',   N'Switch board in the bathroom sparks when used.',      N'Electrical',        N'High',     N'Complete',   DATEADD(day, -12, @today), DATEADD(day, -11, @today), DATEADD(day, -10, @today), 1200, 0,  NULL,        0),
 ('B2', NULL, 'E4', 'V4', N'Camera 3 offline',             N'Parking camera shows no signal.',                     N'CCTV & Security',   N'Medium',   N'Cancelled',  DATEADD(day, -20, @today), NULL,                   NULL,                    800,   0,     NULL,        0),
 ('B2', NULL, NULL, NULL, N'Quarterly pest control',       N'Common areas and basement.',                          N'Pest Control',      N'Low',      N'Open',       DATEADD(day, 10, @today), NULL,                    NULL,                    3000,  12000, N'Quarterly', 0)
) x(b, a, e, v, title, descr, category, priority, status, scheduled, started, completed, est, annual, freq, gen)
JOIN #b b ON b.code = x.b
LEFT JOIN #a a ON a.code = x.a
LEFT JOIN #e e ON e.code = x.e
LEFT JOIN #v v ON v.code = x.v;

-- Income: last 6 months ------------------------------------------------------------------
CREATE TABLE #m (n int PRIMARY KEY, ms date);
INSERT INTO #m (n, ms) SELECT n, DATEADD(month, -n, @m0) FROM (VALUES (0), (1), (2), (3), (4), (5)) v(n);

-- Rent per tenant per month held: this month Pending, Divya (T6) last month Overdue.
INSERT INTO income_records (id, income_entity, income_type, apartment_id, building_id, amount, payment_date, payment_method, status,
                            transaction_reference, notes, attachment_url, IsDeleted, created_at, updated_at, created_by)
SELECT NEWID(), N'ApartmentWise', N'Rent', a.id, b.id, t.rent,
       CASE WHEN m.n = 0 THEN @m0 ELSE DATEADD(day, 4, m.ms) END,
       t.pm,
       s.status,
       CASE WHEN s.status = N'Paid' THEN 'TEST-RENT-' + t.code + '-' + CONVERT(char(6), m.ms, 112) END,
       N'Rent for ' + DATENAME(month, m.ms) + N' ' + CAST(YEAR(m.ms) AS nvarchar(4)),
       CASE WHEN s.status = N'Paid' AND m.n = 1 THEN @doc + N'seed-rent-receipt-' + LOWER(t.code) + N'-' + CONVERT(char(6), m.ms, 112) + N'.pdf' END, 0,
       CAST(CASE WHEN m.n = 0 THEN @m0 ELSE DATEADD(day, 4, m.ms) END AS datetime2), @now, @admin
FROM #t t JOIN #a a ON a.code = t.a JOIN #b b ON b.code = a.b
JOIN #m m ON m.ms >= DATEFROMPARTS(YEAR(t.lease_start), MONTH(t.lease_start), 1) AND (t.move_out IS NULL OR m.ms <= t.move_out)
CROSS APPLY (SELECT CASE WHEN m.n = 0 THEN N'Pending' WHEN m.n = 1 AND t.code = 'T6' THEN N'Overdue' ELSE N'Paid' END) s(status);

-- Maintenance charge per tenant per past month, paid through Nestaway.
INSERT INTO income_records (id, income_entity, income_type, apartment_id, building_id, amount, payment_date, payment_method, status,
                            transaction_reference, notes, attachment_url, IsDeleted, created_at, updated_at, created_by)
SELECT NEWID(), N'ApartmentWise', N'Maintenance', a.id, b.id, a.maint, DATEADD(day, 6, m.ms), N'TransferFromNestaway', N'Paid',
       'TEST-MNT-' + t.code + '-' + CONVERT(char(6), m.ms, 112),
       N'Maintenance for ' + DATENAME(month, m.ms) + N' ' + CAST(YEAR(m.ms) AS nvarchar(4)), NULL, 0,
       CAST(DATEADD(day, 6, m.ms) AS datetime2), @now, @admin
FROM #t t JOIN #a a ON a.code = t.a JOIN #b b ON b.code = a.b
JOIN #m m ON m.n > 0 AND m.ms >= DATEFROMPARTS(YEAR(t.lease_start), MONTH(t.lease_start), 1) AND (t.move_out IS NULL OR m.ms <= t.move_out);

-- Security deposits for leases that started in the window.
INSERT INTO income_records (id, income_entity, income_type, apartment_id, building_id, amount, payment_date, payment_method, status,
                            transaction_reference, notes, attachment_url, IsDeleted, created_at, updated_at, created_by)
SELECT NEWID(), N'ApartmentWise', N'SecurityDeposit', a.id, b.id, t.deposit, t.lease_start, N'BankTransfer', N'Paid',
       'TEST-DEP-' + t.code, N'Security deposit', @doc + N'seed-deposit-receipt-' + LOWER(t.code) + N'.pdf', 0, CAST(t.lease_start AS datetime2), @now, @admin
FROM #t t JOIN #a a ON a.code = t.a JOIN #b b ON b.code = a.b
WHERE t.lease_start >= DATEADD(month, -5, @m0);

-- Building-level other income.
INSERT INTO income_records (id, income_entity, income_type, apartment_id, building_id, amount, payment_date, payment_method, status,
                            transaction_reference, notes, attachment_url, IsDeleted, created_at, updated_at, created_by)
SELECT NEWID(), N'GeneralOthers', N'Others', NULL, b.id, x.amount, x.paid_on, x.pm, N'Paid', x.ref, x.notes, NULL, 0, CAST(x.paid_on AS datetime2), @now, @admin
FROM (VALUES
 ('B1', 15000, DATEADD(day, 2, DATEADD(month, -1, @m0)), N'BankTransfer', 'TEST-OTH-1', N'Terrace mobile tower rent'),
 ('B2',  2000, DATEADD(day, 8, DATEADD(month, -2, @m0)), N'Cash',         'TEST-OTH-2', N'Visitor parking fees')
) x(b, amount, paid_on, pm, ref, notes)
JOIN #b b ON b.code = x.b;

-- Expenses: monthly building bills for the last 6 months (only dates up to today) -----------
INSERT INTO expense_records (id, category, expense_head, specific_item, nature, entity, building_id, apartment_id, vendor_id, amount, expense_date,
                             payment_method, status, reference, description, attachment_url, IsDeleted, created_at, updated_at, created_by)
SELECT NEWID(), x.category, x.head, x.item, x.nature, N'BuildingLevel', b.id, NULL, NULL,
       CASE b.code WHEN 'B1' THEN x.amount_b1 ELSE x.amount_b2 END + (m.n * 173) % 700,
       DATEADD(day, x.day_offset, m.ms), x.pm,
       CASE WHEN m.n = 0 THEN N'PendingPayment' ELSE N'Paid' END,
       'TEST-EXP-' + b.code + '-' + CONVERT(char(6), m.ms, 112) + '-' + x.k,
       x.item + N' - ' + DATENAME(month, m.ms) + N' ' + CAST(YEAR(m.ms) AS nvarchar(4)),
       CASE WHEN x.k = 'E' AND m.n = 1 THEN @doc + N'seed-electricity-bill-' + LOWER(b.code) + N'-' + CONVERT(char(6), m.ms, 112) + N'.pdf' END, 0,
       CAST(DATEADD(day, x.day_offset, m.ms) AS datetime2), @now, @admin
FROM (VALUES
 ('E', N'Utility',     N'Electrical Bill',  N'Common area electricity + Motors', N'Service', N'BankTransfer', 8500,  6200,  9),
 ('W', N'Utility',     N'Sweet Water Bill', N'Municipality/Water Board Bill',    N'Service', N'Online',       1800,  1400, 11),
 ('S', N'Operational', N'Watchman Salary',  N'Monthly Salary',                   N'Service', N'Cash',        15000, 15000,  0),
 ('C', N'Utility',     N'Cleaning Works',   N'Daily Cleaning',                   N'Service', N'UPI',          6000,  4500,  4)
) x(k, category, head, item, nature, pm, amount_b1, amount_b2, day_offset)
CROSS JOIN #b b
CROSS JOIN #m m
WHERE DATEADD(day, x.day_offset, m.ms) <= @today;

-- One-off expenses (vendor, flat-specific, general, draft, pending, water tanker).
INSERT INTO expense_records (id, category, expense_head, specific_item, nature, entity, building_id, apartment_id, vendor_id, amount, expense_date,
                             payment_method, status, reference, description, attachment_url,
                             tanker_number, liters_filled, time_of_delivery, delivery_driver_name, manager_in_attendance,
                             IsDeleted, created_at, updated_at, created_by)
SELECT NEWID(), x.category, x.head, x.item, x.nature, x.entity, b.id, a.id, v.id, x.amount, x.spent_on, x.pm, x.status, x.ref, x.descr,
       CASE WHEN x.status <> N'Draft' THEN @doc + N'seed-expense-' + LOWER(x.ref) + N'.pdf' END,
       x.tanker, x.liters, CASE WHEN x.tanker IS NOT NULL THEN DATEADD(minute, 630, CAST(x.spent_on AS datetime2)) END,
       CASE WHEN x.tanker IS NOT NULL THEN N'Ramesh (test)' END, CASE WHEN x.tanker IS NOT NULL THEN N'Test Manager' END,
       0, CAST(x.spent_on AS datetime2), @now, @admin
FROM (VALUES
 (N'Utility',     N'Supplemental Water Supply',  N'Water Tanker',          N'Material', N'BuildingLevel',     'B1', NULL,   NULL, 3500,  DATEADD(day, -12, @today),                N'Cash',         N'Paid',           'TEST-ONE-1', N'Tanker during supply cut', N'KA-01-AB-1234', 6000),
 (N'Maintenance', N'Elevator Maintenance',       N'AMC Charges',           N'Service',  N'BuildingLevel',     'B1', NULL,   'V3', 12000, DATEADD(day, 15, DATEADD(month, -2, @m0)), N'BankTransfer', N'Paid',           'TEST-ONE-2', N'Quarterly AMC instalment', NULL, NULL),
 (N'Utility',     N'Plumbing Works',             N'Tap/Mixer Replacement', N'Material', N'ApartmentSpecific', 'B1', 'G201', 'V1', 1450,  DATEADD(day, -5, @today),                 N'UPI',          N'Paid',           'TEST-ONE-3', N'Kitchen mixer replaced',   NULL, NULL),
 (N'Maintenance', N'Bore Water to Sump Motor',   N'Motor Rewinding',       N'Service',  N'BuildingLevel',     'B1', NULL,   'V5', 7800,  DATEADD(day, -1, @today),                 N'BankTransfer', N'PendingPayment', 'TEST-ONE-4', N'Borewell pump rewinding',  NULL, NULL),
 (N'Tax',         N'Income Tax',                 N'Advance Tax',           N'Others',   N'General',           NULL, NULL,   NULL, 25000, DATEADD(day, 14, DATEADD(month, -3, @m0)), N'BankTransfer', N'Paid',           'TEST-ONE-5', N'Advance tax instalment',   NULL, NULL),
 (N'Capital',     N'Addition of Equipment',      N'New CCTV Camera',       N'Material', N'BuildingLevel',     'B2', NULL,   'V4', 9500,  DATEADD(day, -20, @today),                N'Card',         N'Paid',           'TEST-ONE-6', N'Extra camera for parking', NULL, NULL),
 (N'Utility',     N'Generator Diesel',           N'Diesel Purchase',       N'Material', N'BuildingLevel',     'B1', NULL,   NULL, 6400,  DATEADD(day, 20, DATEADD(month, -1, @m0)), N'Cash',         N'Paid',           'TEST-ONE-7', N'Diesel for generator',     NULL, NULL),
 (N'Utility',     N'Painting Works',             N'Touch-up Work',         N'Service',  N'BuildingLevel',     'B2', NULL,   NULL, 3000,  @today,                                   N'Cash',         N'Draft',          'TEST-ONE-8', N'Lobby touch-up (draft)',   NULL, NULL)
) x(category, head, item, nature, entity, b, a, v, amount, spent_on, pm, status, ref, descr, tanker, liters)
LEFT JOIN #b b ON b.code = x.b
LEFT JOIN #a a ON a.code = x.a
LEFT JOIN #v v ON v.code = x.v;

COMMIT TRANSACTION;

SELECT 'users' AS [table], COUNT(*) AS [rows] FROM users
UNION ALL SELECT 'buildings', COUNT(*) FROM buildings
UNION ALL SELECT 'owners', COUNT(*) FROM owners
UNION ALL SELECT 'apartments', COUNT(*) FROM apartments
UNION ALL SELECT 'tenants', COUNT(*) FROM tenants
UNION ALL SELECT 'vendors', COUNT(*) FROM vendors
UNION ALL SELECT 'equipment', COUNT(*) FROM equipment
UNION ALL SELECT 'amc_contracts', COUNT(*) FROM amc_contracts
UNION ALL SELECT 'maintenance_requests', COUNT(*) FROM maintenance_requests
UNION ALL SELECT 'income_records', COUNT(*) FROM income_records
UNION ALL SELECT 'expense_records', COUNT(*) FROM expense_records;
