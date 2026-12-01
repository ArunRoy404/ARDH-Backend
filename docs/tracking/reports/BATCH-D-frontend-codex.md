Status: COMPLETE — Batch D implemented; build passes; lint matches the expected 22 remaining problems. All changes are uncommitted and unpushed.

Date: 2026-12-01 (Asia/Dhaka)

## Scope and safety

- First command: `git branch --show-current` returned `roy`. Confirmed a clean frontend working tree before editing; final branch remains `roy`.
- Implementation changes are confined to the 22 frontend files listed below. This report is the only file written in the backend repo.
- No staging, commits, pushes, deployment, production access, dependency changes, or browser testing.

## Files changed

Paths below are relative to `C:\Users\ROY\Desktop\works\ardh-frontend`:

- `eslint.config.js`
- `src/components/DashboardPage/DashboardStat/DashboardStat.jsx`
- `src/components/DashboardLayout/Logout.jsx`
- `src/css/index.css`
- `src/components/ui/avatar.jsx`
- `src/components/ui/breadcrumb.jsx`
- `src/components/ui/card.jsx`
- `src/components/ui/dialog.jsx`
- `src/components/ui/dropdown-menu.jsx`
- `src/components/ui/label.jsx`
- `src/components/ui/select.jsx`
- `src/components/ui/sheet.jsx`
- `src/components/ui/table.jsx`
- `src/components/Reports/ReportsStats/ReportsStats.jsx`
- `src/components/DashboardPage/RecentActivities/RecentActivities.jsx`
- `src/components/Settings/HistoryCardAction/HistoryDelete.jsx`
- `src/components/shared/BulkUpload/BulkUploadHistory.jsx`
- `src/components/shared/Form/FormInput/CommonCheckbox.jsx`
- `src/components/shared/Form/FormInput/CommonTimeInput.jsx`
- `src/components/shared/Form/FormAction/FormAction.jsx`
- `src/components/shared/Form/FormContainer/FormContainer.jsx`
- `src/components/Settings/HistoryView.jsx`

Report added: `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\reports\BATCH-D-frontend-codex.md`.

## D1 — Real issues

1. **Dashboard hook order:** moved `useDashboardStats(buildingId, { enabled: !propStats })` before all returns. Direct-stat mode disables this query; API mode retains the existing building filter and loading/error/stat rendering. The hook already accepts and spreads query options, so `dashboard.hook.js` needed no edit. Both rendering branches are otherwise unchanged.
2. **Logout button nesting:** removed the `DialogTrigger` wrapper and import. `TooltipTrigger` now uses `render={<Button ... onClick={() => setOpen(true)} />}`, with the original icon as its child. The trigger composes into one button, retains its original styling and tooltip, and opens the controlled dialog. Dialog content, Cancel/Log Out buttons, and logout mutation behavior are unchanged. Verified by source review; no browser testing was performed.
3. **Unused CSS:** searched all of `src/` for `transition-screen-bg` and `path-to-image`; only the class definition/placeholder matched. Removed that class and its adjacent explanatory comment block. Repeated search found no matches.
4. **Node config globals:** added a scoped ESLint block for `vite.config.js` and `eslint.config.js` with `languageOptions.globals: globals.node`. Left `vite.config.js` unchanged and reused the existing `globals` dependency.

## D2 — Safe cleanup

- Confirmed no `React.` references or other React identifier usage in the nine named UI files and `ReportsStats.jsx`; removed only their unused React imports.
- Removed the unused `totalPages` memo in `RecentActivities.jsx`; retained `useMemo` for `params` and `activities`.
- Confirmed import-only usage, then removed `DialogHeader` from `HistoryDelete.jsx`, `Download` from `BulkUploadHistory.jsx`, `cn` from `CommonCheckbox.jsx`, and `Clock` from `CommonTimeInput.jsx`.
- Confirmed the four `FormAction` callers pass no `variant`, and the component has no rest-prop forwarding. Removed only the unused parameter; retained the existing link variant.
- Confirmed no caller passes `formClassName`. Applied it to the form with `className={cn("space-y-5", formClassName)}`.
- Removed only the redundant `!!` from the `item.restoredAt` ternary condition in `HistoryView.jsx`; retained other boolean conversions.
- Left all findings in the three excluded React Hooks rule groups intact. Added no rule disables or suppression comments.

## Lint before/after

Executed the `npm run lint` script through `npm.cmd run lint` because PowerShell execution policy blocks the `npm.ps1` launcher. No execution policy was changed.

| Rule | Before | After |
| --- | ---: | ---: |
| `no-unused-vars` | 17 errors | 0 |
| `no-undef` | 2 errors | 0 |
| `no-extra-boolean-cast` | 1 error | 0 |
| `react-hooks/rules-of-hooks` | 1 error | 0 |
| `react-hooks/set-state-in-effect` | 7 errors | 7 errors |
| `react-hooks/exhaustive-deps` | 6 warnings | 6 warnings |
| `react-hooks/incompatible-library` | 9 warnings | 9 warnings |
| **Total** | **43 (28 errors, 15 warnings)** | **22 (7 errors, 15 warnings)** |

Both lint runs exit 1; the final run contains only the three explicitly excluded rule groups, exactly as requested.

## Build and final checks

- `npm.cmd run build`: **PASS**, exit 0; Vite transformed 4,198 modules and completed in 14.16 seconds.
- The `<path-to-image>` warning is gone. The build emitted a plugin timing advisory; no change was made for it.
- `git diff --check`: **PASS**.
- Reviewed the complete diff and confirmed only the named frontend files changed. `dashboard.hook.js`, `vite.config.js`, and dependency manifests remain unchanged.
- Browser testing omitted as instructed. Runtime UI interactions were not exercised.
