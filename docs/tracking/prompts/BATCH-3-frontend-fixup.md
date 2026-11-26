# Codex task — Batch 3 FIX-UP, FRONTEND (3 small fixes)

Same repo and branch as your Batch 3 task: `C:\Users\ROY\Desktop\works\ardh-frontend`, branch **`roy`**. These are the pre-existing issues you reported in "Not changed but noticed"; they are now approved for fixing.

## Fixes (change only what is listed)

### F1. Stop logging the admin password — `src/components/shared/CommonDeleteDialog/CommonDeleteDialog.jsx`
Remove the `console.log(...)` in `onSubmit` that prints the submitted form data (it contains `adminPassword`). Do not log the password or the form data anywhere else. Leave the rest of `onSubmit` as it is.

### F2. Correct the dialog wording — same file
All 16 callers of `CommonDeleteDialog` perform **soft deletes** that are recorded in Deleted History and can be restored (verified on the backend). Permanent deletion uses a different dialog (`HistoryDelete.jsx`) — do not touch that one.
Replace
"You are about to permanently delete **{itemName}**. This action cannot be undone."
with
"You are about to delete **{itemName}**. It will be moved to Deleted History (Settings → Deleted History), where it can be restored if needed."
Keep the same markup/styling (the item name stays highlighted), keep the "Enter the admin password to proceed." line and the title "Confirm Deletion".

### F3. Refresh equipment after maintenance deletes — `src/hooks/maintenance.hook.js`
Deleting an Open / In Progress / Pending maintenance request linked to equipment sets that equipment back to "Operational" on the backend. In **both** the single-delete hook and `useBulkDeleteMaintenance`, also invalidate `QUERY_KEYS.equipment.all()` on success (the existing status-update hook in the same file already does this — follow its pattern). Change nothing else in the hooks.

## Hard rules
- Confirm branch `roy` first; if not, stop and report.
- Change only the two files above.
- `npm run build` must pass; lint totals must not get worse (29 errors / 15 warnings before).
- One commit, staging only those two files (`git add <paths>`). Do **not** push.

## Report (required)
Write `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\reports\BATCH-3-frontend-fixup-codex.md` (do not commit it) with: Status · Commit · Files changed · F1–F3 what changed · Lint/build · Anything noticed.
Then reply in chat with just the Status line and the report path.
