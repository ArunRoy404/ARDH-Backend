# Attachments for Excel bulk uploads

Put the files for one Excel sheet in one optional ZIP. In each row's attachment column, enter the file name with its extension, such as `receipt-001.pdf`. You can also leave the cell blank or enter an existing `http://` or `https://` link.

| Module | Excel attachment column |
| --- | --- |
| Tenants | `IdProofAttachmentUrl` |
| Income, expenses, equipment | `AttachmentUrl` |
| Maintenance | `ReceiptAttachmentUrl` |

Apartments and owners have no attachment column.

- File matching ignores folders and capitalization. For example, `receipt-001.pdf` matches `Receipts/Receipt-001.PDF`. Give every file a unique name across the ZIP.
- Allowed extensions are `.pdf`, `.jpg`, `.jpeg`, `.png`, `.webp`, `.doc`, `.docx`, `.xls`, and `.xlsx`.
- Folder entries, folders named `__MACOSX`, and the files `.DS_Store`, `Thumbs.db`, and `desktop.ini` are ignored.
- If several rows name the same file, those rows reuse the same attachment URL.

## Limits

An admin can change the three limits in **Settings → Bulk upload attachments**.

| Limit | Default | Allowed range |
| --- | ---: | --- |
| Max zip size | 100 MB | 10–500 MB |
| Max size per file after decompression | 10 MB | 1–100 MB, up to the max zip size |
| Max number of files | 1,000 | 1–5,000 |

The server accepts ZIP files up to the configured limit, with a fixed ceiling of 500 MB.

Users with upload access can call `GET /api/upload/attachments-zip/limits` to read `maxZipSizeMb`, `maxFileSizeMb`, `maxFiles`, and `allowedExtensions`.

## API workflow

1. Upload the Excel file to `POST /api/upload/xlsx`.
2. If the sheet names files, upload the ZIP to `POST /api/upload/attachments-zip` with the multipart field `file`. The response contains `url` and `fileCount`.
3. Start the job with `POST /api/bulk-upload`. Supply `module`, the Excel `fileUrl`, and the optional `attachmentsZipUrl` returned by the ZIP upload.

## Errors

ZIP validation returns one of these messages before the job starts. Messages for unsupported, oversized, and duplicate files list up to 10 names.

| Cause | Message |
| --- | --- |
| No file was sent | No file uploaded. |
| Wrong extension | Invalid file format. Only .zip files are allowed. |
| ZIP is too large | The attachments zip must be ‹limit› MB or smaller. |
| Invalid archive | The uploaded file could not be opened as a zip archive. |
| Too many files | The attachments zip may contain at most ‹limit› files. |
| Unsupported files | The attachments zip contains unsupported file types: ‹names›. |
| Oversized files | These attachments exceed the ‹limit› MB per-file limit: ‹names›. |
| Duplicate names | The attachments zip contains duplicate file names: ‹names›. |

If the start request says the attachments ZIP could not be found, upload it again and use the new URL.

Attachment errors for individual rows appear in the processed Excel file's `error` column.

| Cause | Error shown for the row |
| --- | --- |
| The cell contains a local path | '‹value›' is a file path on a computer and can't be opened online. Put the file in the attachments zip and write only its file name (e.g. receipt.pdf). |
| The cell contains a file name and no ZIP was provided | Attachment '‹name›' needs the attachments zip. Upload a zip that contains this file. |
| The ZIP does not contain the named file | File '‹name›' was not found in the attachments zip. |
| The file exceeds the limit during extraction | Attachment '‹name›' exceeds the ‹limit› MB per-file limit. |
