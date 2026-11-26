# Batch 4 backend limits fix-up

## Status

Done

## Commit

`e399c28 Expose attachment ZIP limits to uploaders` on `roy`.

## Files changed

- `src/CleanArchitecture/Web/Controller/UploadController.cs` adds the limits GET and shares settings lookup with the ZIP upload.
- `docs/bulk-upload-attachments.md` documents the endpoint and its response fields.
- `postman/Ardh_Postman_Collection.json` adds the limits request beside the ZIP upload request.

## F1–F2

- **F1** — `GET /api/upload/attachments-zip/limits` requires authentication and applies the same viewer restriction as ZIP upload. It returns only the top-level fields `maxZipSizeMb`, `maxFileSizeMb`, `maxFiles`, and `allowedExtensions`. The three numeric fields use the stored values, with defaults of 100, 10, and 1,000 when the settings row is absent. The controller reads the private extension collections from `BulkAttachmentLimits` once and filters them with its public allow-list predicate, keeping the source of the list in the existing constants class. The action includes an XML summary and Swagger metadata.
- **F2** — The guide describes the new endpoint. The Postman collection parses as valid JSON, and the GET request is immediately after the ZIP upload request.

## Build

`dotnet build --nologo -t:Rebuild` passed before and after the fix with 34 existing warnings and zero errors. The warning lists matched.

An isolated controller smoke check passed for configured and default limits, the four JSON fields, the nine allowed extensions, and viewer denial. It used a stub settings repository. The API and database were unused, and the commit is local.
