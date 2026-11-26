# Codex task — Batch 4 FIX-UP 2, BACKEND (replace reflection with a public list)

Same repo/branch: `C:\Users\ROY\Desktop\works\ARDH-Backend`, branch **`roy`**. Review feedback on `e399c28`: the endpoint works, but `UploadController` reads the allowed extensions via **reflection over private static fields** of `BulkAttachmentLimits`. That is fragile (renaming/adding a private field changes the API output silently). Replace it with a public member.

## Change
1. `src/CleanArchitecture/Domain/Constants/BulkAttachmentLimits.cs`: add
   `public static IReadOnlyList<string> AllowedExtensions { get; }` — the image + document extensions combined, distinct, ordered ordinally (same 9 values the endpoint returns today: `.doc .docx .jpeg .jpg .pdf .png .webp .xls .xlsx`), built from the existing private sets so there is still one source of truth.
2. `src/CleanArchitecture/Web/Controller/UploadController.cs`: delete the reflection-based `AttachmentZipExtensions` field and the `System.Reflection` using (and any using that becomes unused); return `BulkAttachmentLimits.AllowedExtensions` instead. Response shape and values must stay identical.

## Hard rules
- Confirm branch `roy`. Change only those two files. No other behaviour change.
- `dotnet build` passes with no new warnings. If files are locked by a running app, report it — do not kill processes.
- One commit, staging only those two files. Do **not** push.

## Report
Write `docs/tracking/reports/BATCH-4-backend-fixup-2-codex.md` (do not commit it): Status · Commit · Files changed · Build. Then reply in chat with just the Status line and the report path.
