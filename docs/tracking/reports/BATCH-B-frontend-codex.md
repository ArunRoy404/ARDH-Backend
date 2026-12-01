Status: PASS

# Batch B frontend — admin password out of the URL

Confirmed `git branch --show-current` returned `roy` and `git status --short` was empty before changes. All implementation changes are in the frontend repo. This report is the only file written in the backend repo. No staging, commits, pushes, deployment, or browser testing performed.

## Files changed

Updated 13 single-delete mutations across 12 frontend files. Every mutation now uses only `headers: password ? { "X-Admin-Password": password } : undefined` for the admin password.

| Frontend file | Mutation(s) | Change |
| --- | --- | --- |
| `src/hooks/amcContracts.hook.js` | `useDeleteAmcContract` | Replaced password query params with header. |
| `src/hooks/apartment.hook.js` | `useDeleteApartment` | Removed password query params; retained header. |
| `src/hooks/building.hook.js` | `useDeleteBuilding` | Removed password query params; retained header. |
| `src/hooks/deletedHistory.hook.js` | `useDeletePermanentlyDeletedHistory` | Removed password query params; retained header. |
| `src/hooks/equipment.hook.js` | `useDeleteEquipment` | Replaced password query params with header. |
| `src/hooks/expense.hook.js` | `useDeleteExpense` | Removed password query params; retained header. |
| `src/hooks/income.hook.js` | `useDeleteIncome` | Removed password query params; retained header. |
| `src/hooks/maintenance.hook.js` | `useDeleteMaintenance` | Removed password query params; retained header. |
| `src/hooks/owner.hook.js` | `useDeleteOwner` | Removed password query params; retained header. |
| `src/hooks/tenant.hook.js` | `useDeleteTenant`, `useDeleteMoveOut` | Removed password query params from both; retained headers. |
| `src/hooks/user.hook.js` | `useDeleteUser` | Removed password query params; retained header. |
| `src/hooks/vendor.hook.js` | `useDeleteVendor` | Replaced password query params with header. |

Searched all of `src/` for password references and URL/query patterns, including conditional password params, `params: { password`, `?password=`, `&password=`, and URL/search-parameter APIs. No additional admin-password URL/query cases found. After the changes, no password query patterns remain and all 13 expected header entries are present.

Login, reset-password, change-password, bulk-delete request bodies, toasts, dialogs, and cache invalidation remain unchanged.

## Build/lint

- `npm.cmd run build`: PASS, exit 0. Vite completed in 14.36 seconds. Non-fatal output included an unresolved `<path-to-image>` placeholder and plugin timing advisory.
- `npm.cmd run lint`: exit 1 with the existing 43 problems: **28 errors / 15 warnings**, matching the baseline run and the task ceiling. No diagnostics in any of the 12 touched files.
- Used `npm.cmd` because PowerShell execution policy blocks the `npm.ps1` wrapper.
- `git diff --check`: PASS.
- Final frontend branch: `roy`; only the 12 listed hook files are modified, all unstaged and uncommitted. This report is also uncommitted.
