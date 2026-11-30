# Codex task — Batch D, FRONTEND (code tidy-up, no visible change)

Repo: `C:\Users\ROY\Desktop\works\ardh-frontend`, branch **`roy`**. Lint today: **43 problems (28 errors, 15 warnings)**. Fix only the items below. **No visible or behavioural change for users.** Leave every other lint warning alone (see "Do NOT fix").

## D1 — Real issues
1. **`src/components/DashboardPage/DashboardStat/DashboardStat.jsx:26` — hook after early return (rules-of-hooks).** `useDashboardStats(buildingId)` is called after `if (propStats) return ...`. Move the hook call to the top, before any return, so it runs on every render; when `propStats` is given, the query must **not** fetch (use the hook's/React Query's `enabled` option — check `src/hooks/dashboard.hook.js`; if the hook doesn't accept options, add an optional `options`/`enabled` parameter there without changing its existing callers' behaviour). Rendering stays exactly as now for both modes (Dashboard page with `buildingId`, Building details / Maintenance details with `stats`).
2. **`src/components/DashboardLayout/Logout.jsx:33-37` — button inside a button.** The UI components are Base UI, which use the `render` prop, not `asChild`; `asChild` is ignored, so `TooltipTrigger` → `DialogTrigger` → `Button` renders nested `<button>`s. Fix it so **one** `<button>` is rendered with the same look, the "Logout" tooltip on hover/focus, and a click that opens the logout dialog. Preferred: the dialog is already controlled (`open` / `setOpen`), so use `<TooltipTrigger render={<Button ... onClick={() => setOpen(true)} />}>` (icon as child) and drop the `DialogTrigger` there — or the equivalent nested `render` pattern if cleaner. Keep the dialog content, Cancel/Log Out buttons and logout behaviour unchanged.
3. **`src/css/index.css` ~line 275-281 — unused `.transition-screen-bg` class** containing the placeholder `url(<path-to-image>)` (source of the Vite build warning). It is not used anywhere in `src/` — confirm with a search, then delete the class and its comment block.
4. **`vite.config.js` — `no-undef` for `__dirname` / `process`.** Config files run in Node. In `eslint.config.js` add a block for `vite.config.js` (and `eslint.config.js`) with `languageOptions.globals: globals.node`. Do not change `vite.config.js` itself.

## D2 — Safe clean-up
Remove what is unused (verify each is really unused first):
- Unused `import * as React from "react"` in `src/components/ui/`: `avatar.jsx`, `breadcrumb.jsx`, `card.jsx`, `dialog.jsx`, `dropdown-menu.jsx`, `label.jsx`, `select.jsx`, `sheet.jsx`, `table.jsx`; and the `React` import in `src/components/Reports/ReportsStats/ReportsStats.jsx`. Only remove if `React.` is not used anywhere in the file.
- `src/components/DashboardPage/RecentActivities/RecentActivities.jsx:30` unused `totalPages` (remove the `useMemo`; keep `useMemo` import if still used).
- `src/components/Settings/HistoryCardAction/HistoryDelete.jsx:5` unused `DialogHeader` import.
- `src/components/shared/BulkUpload/BulkUploadHistory.jsx:2` unused `Download` import.
- `src/components/shared/Form/FormInput/CommonCheckbox.jsx:3` unused `cn`; `CommonTimeInput.jsx:2` unused `Clock`.
- `src/components/shared/Form/FormAction/FormAction.jsx:4` unused `variant` prop — no caller passes it and there is no `...rest`; remove it from the parameter list.
- `src/components/shared/Form/FormContainer/FormContainer.jsx:30` unused `formClassName` prop — it is documented but was never applied. Apply it: `className={cn("space-y-5", formClassName)}` on the `<form>` (no caller passes it today, so nothing changes visually).
- `src/components/Settings/HistoryView.jsx:226` redundant `!!` (no-extra-boolean-cast) — remove the double negation only.

## Do NOT fix (leave as is)
- `react-hooks/set-state-in-effect` (7), `react-hooks/exhaustive-deps` (6), `react-hooks/incompatible-library` (9). Do not disable these rules and do not add `eslint-disable` comments for them.

## Expected result
`npm run lint` ≈ **22 problems** (only the three rule groups above remain). `npm run build` passes **without** the `<path-to-image>` warning.

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main`. **No browser testing.** No new dependencies (`globals` is already installed).
- Touch only the files named above (plus `dashboard.hook.js` only if needed for D1.1).

## Report
Write `docs/tracking/reports/BATCH-D-frontend-codex.md` **in the backend repo** (`C:\Users\ROY\Desktop\works\ARDH-Backend`, not committed): Status · Files changed · D1 (1–4, how each was fixed) · D2 (list) · Lint before/after (by rule) · Build (warning gone?).
Then reply in chat with just the Status line and the report path.
