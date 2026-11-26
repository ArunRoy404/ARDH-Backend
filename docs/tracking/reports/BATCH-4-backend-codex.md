# Batch 4 backend implementation

## Status

Done

## Commits

- `c45c36f Persist documents and bulk uploads in Docker volumes`
- `6783fb0 Add configurable bulk attachment limits and migration`
- `3f5bffb Upload ZIP attachments and resolve bulk upload row files`
- `becb793 Document ZIP attachment uploads and proxy limits`

## Files changed

- `docker-compose.yml` mounts the named document and bulk-upload volumes on the API service.
- `src/CleanArchitecture/Domain/Constants/BulkAttachmentLimits.cs` defines defaults, validation limits, allowed extensions, and junk rules.
- `src/CleanArchitecture/Domain/Entities/Setting.cs` adds the three limit properties with their defaults.
- `src/CleanArchitecture/Domain/Entities/BulkUpload.cs` adds the nullable attachments ZIP URL.
- `src/CleanArchitecture/Infrastructure/Data/Configurations/SettingConfiguration.cs` maps the three limit defaults.
- `src/CleanArchitecture/Infrastructure/Data/Configurations/BulkUploadConfiguration.cs` maps the nullable URL to `attachments_zip_url`.
- `src/CleanArchitecture/Infrastructure/Migrations/20261126200820_AddBulkAttachmentLimits.cs` adds the four columns and drops them on rollback.
- `src/CleanArchitecture/Infrastructure/Migrations/20261126200820_AddBulkAttachmentLimits.Designer.cs` records the EF model for the migration.
- `src/CleanArchitecture/Infrastructure/Migrations/ApplicationDbContextModelSnapshot.cs` records the four new properties in the current EF model.
- `src/CleanArchitecture.Shared/Models/Setting/SettingViewModel.cs` exposes the three limits.
- `src/CleanArchitecture.Shared/Models/Setting/SettingUpdateRequest.cs` accepts the three optional limit fields.
- `src/CleanArchitecture/Application/Services/SettingService.cs` validates and saves effective limits and returns their current values.
- `src/CleanArchitecture/Web/Controller/UploadController.cs` accepts the ZIP multipart upload, validates the archive, and returns its URL and file count.
- `src/CleanArchitecture/Web/Middlewares/LoggingMiddleware.cs` lets the ZIP endpoint set its request limit before the body is read.
- `src/CleanArchitecture/Application/Common/Utilities/BulkAttachmentZip.cs` enumerates eligible ZIP entries by file name across both slash conventions.
- `src/CleanArchitecture/Application/Common/Utilities/UploadFileStorage.cs` shares GUID-based storage and URL generation with manual uploads and removes partial files after failed copies.
- `src/CleanArchitecture.Shared/Models/BulkUpload/BulkUploadStartRequest.cs` accepts an optional `attachmentsZipUrl`.
- `src/CleanArchitecture/Application/Services/BulkUploadService.cs` associates ZIPs with jobs and resolves the five attachment fields before creating rows.
- `deploy/nginx-ardh-api.conf.example` sets the ZIP route's body size and timeouts and records the matching frontend proxy requirement.
- `docs/bulk-upload-attachments.md` explains ZIP preparation, limits, the API workflow, and upload and row errors.
- `postman/Ardh_Postman_Collection.json` adds ZIP upload, optional ZIP URLs on the five applicable start requests, and the three Settings fields.
- `docs/tracking/reports/BATCH-4-backend-codex.md` records implementation and verification and stays uncommitted.

## Spec mapping

- **A1** — `docker-compose.yml` adds `api-documents:/app/document` and `api-bulk-uploads:/app/bulk-upload` and declares both volumes. `docker compose config` confirmed the two mounts.
- **A2** — Settings GET returns the three limits. Settings PUT validates the effective values after applying any supplied fields to the stored values. Omitted or null fields keep their stored values. EF generated a single migration with the columns below.
- **A3** — `UploadController.UploadAttachmentsZip` inherits upload authorization and sets both request limits to 520 MiB. It checks file presence and extension, ZIP size, archive readability, eligible file count, extensions, declared uncompressed entry size, and duplicates in that order. `JsonResult` produces the specified top-level `{ url, fileCount }` and 400 `{ message }` bodies. Request-body logging skips this route because reading the body before MVC runs prevents MVC from raising Kestrel's limit.
- **A4** — `BulkUploadService.StartAsync` normalizes ZIP URLs the same way as Excel URLs and looks for the ZIP in the configured bulk-upload folder. The background job opens the ZIP once and resolves the five attachment fields before `CreateRecord`. It leaves blank cells and web links as provided, rejects local paths and unresolved file names, and records errors through the existing row failure flow. A successful copy is cached by case-insensitive file name for the job.
- **A5** — The Nginx example adds the route-specific 520m limit and the three 300s timeouts. The user guide and Postman changes are included. The Postman collection and six updated JSON request bodies parsed successfully.

## Migration contents

`20261126200820_AddBulkAttachmentLimits`

| Table | Column | SQL type | Nullable | Database default |
| --- | --- | --- | --- | --- |
| `settings` | `BulkZipMaxFileSizeMb` | `int` | No | `10` |
| `settings` | `BulkZipMaxFiles` | `int` | No | `1000` |
| `settings` | `BulkZipMaxSizeMb` | `int` | No | `100` |
| `bulk_uploads` | `attachments_zip_url` | `nvarchar(1000)` | Yes | None |

Generated using `dotnet ef migrations add` and a temporary design-time factory configured with the SQL Server provider and no connection string. The factory was removed after scaffolding. Inspection confirmed four `AddColumn` calls in `Up` and four matching `DropColumn` calls in `Down`.

## ZIP safety

- **Zip slip** — Entry names are used for matching only. Output paths use a configured image or document folder, a generated GUID, and a checked extension.
- **Oversize entries** — ZIP upload checks the declared uncompressed size. Extraction counts the bytes actually read and fails the row before writing a chunk that would exceed the current per-file limit. A failed copy removes its partial output.
- **Junk** — Folder entries, files under any `__MACOSX` directory, and the names `.DS_Store`, `Thumbs.db`, and `desktop.ini` are skipped for validation, counting, and extraction.

## Build

| Command | Result | Warnings | Errors |
| --- | --- | ---: | ---: |
| `dotnet build --nologo` before changes | Passed | 34 | 0 |
| `dotnet build --nologo -t:Rebuild` after changes | Passed | 34 | 0 |

The final build reported no new warnings. The two existing nullable warnings in `BulkUploadService.cs` moved with their declarations. Runtime acceptance is reserved for the local reviewer. The application was never started, no database was connected or updated, and no changes were pushed.

## Not changed but noticed

- The existing permission filter requires admin permission for Settings GET as well as PUT. Eligible non-admin users can upload attachments, and server-side validation still uses the configured limits.
- The startup initializer already applies migrations, contains a fallback schema change for `progress_percentage`, and can update legacy user permissions. This behavior is outside Batch 4 and was left untouched.
- The build still reports the existing AutoMapper 12.0.1 security advisories.

## Open questions

- Which read endpoint should Part B use to show the current limits to non-admin users who can run bulk uploads? The existing Settings GET route requires admin permission.
