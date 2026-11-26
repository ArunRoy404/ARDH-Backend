## Status

Done

## Commit

`f621621 Fix delete dialog and maintenance equipment refresh`

## Files changed

- `src/components/shared/CommonDeleteDialog/CommonDeleteDialog.jsx` removes the form submission log and updates the confirmation copy.
- `src/hooks/maintenance.hook.js` refreshes equipment queries after a successful single or bulk maintenance delete.

## F1–F3

- **F1** Removed the log of submitted form data, including the admin password. The remaining submit logic is unchanged.
- **F2** The dialog now says the item moves to Deleted History (Settings → Deleted History) and can be restored. The highlighted item name, dialog title, and password instructions are preserved.
- **F3** Added `QUERY_KEYS.equipment.all()` invalidation to the success handlers of `useDeleteMaintenance` and `useBulkDeleteMaintenance`.

## Lint / build

- `npm run lint` reported 29 errors and 15 warnings both before and after the fixup. Targeted lint on both changed files passed.
- `npm run build` passed.

## Anything noticed

Vite still reports the existing unresolved `<path-to-image>` reference.
