# Batch 4 backend fix-up 2

## Status

Done

## Commit

`bbdd0be Expose ZIP attachment extensions through a public list` on `roy`. The commit is local.

## Files changed

- `src/CleanArchitecture/Domain/Constants/BulkAttachmentLimits.cs` exposes a read-only list built from the two existing extension sets, deduplicated case-insensitively and sorted ordinally.
- `src/CleanArchitecture/Web/Controller/UploadController.cs` uses the public list for the ZIP limits response and removes the reflection code and unused imports.

## Build

`dotnet build --nologo -t:Rebuild` passed before and after the change with the same 34 warnings and zero errors. An isolated controller smoke check confirmed the four JSON fields, the nine extensions in the same order, the configured and default limits, and viewer denial.
