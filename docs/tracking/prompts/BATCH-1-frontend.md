# Codex task — Batch 1, FRONTEND (Part A)

You are working in the repo `C:\Users\ROY\Desktop\works\ardh-frontend` (Vite + React 19, React Router 7, TanStack Query, zustand), branch **`roy`**.

## What to do
Implement **Part A** of the spec at
`C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\specs\BATCH-1.md` exactly as written.
- Read the spec fully before starting, including "Rules for the implementer".
- For context only, read the P-01 section of `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\ISSUES.md`.
- Ignore Parts B and C (they are for the backend repo).

## Hard rules
- Confirm you are on branch `roy` in `ardh-frontend` before changing anything (`git branch --show-current`). If not, stop and report.
- Change only `src/hooks/useUrlFilters.js` and `src/components/shared/CommonSearch/CommonSearch.jsx`. If you believe another file must change, explain why in the report instead of changing it.
- Do not change any file in the `ARDH-Backend` repo except creating the report file below.
- `npm run lint` and `npm run build` must both pass.
- One commit for Part A. **Stage only the files you changed** (`git add <paths>`) — never `git add -A` / `git add .`, because `docs/TRACKING.md` is uncommitted and must not be committed. Do **not** push.

## Report (required)
When done, write `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\reports\BATCH-1-frontend-codex.md` (do not commit it) with exactly these sections:

1. **Status** — Done / Partially done / Blocked (one line).
2. **Commits** — `<short sha> <message>`.
3. **Files changed** — each path + one line on what changed.
4. **Spec mapping** — for A1 and A2: what you implemented and any deviation from the spec with the reason.
5. **Lint / build** — results of `npm run lint` and `npm run build`.
6. **Callers checked** — list the components that use `useUrlFilters` and/or `CommonSearch`, and confirm none of them relied on the old mount-time `onSearch` call (or name any that did).
7. **Not changed but noticed** — anything worth flagging.
8. **Open questions** — anything ambiguous in the spec and what you chose.

Then reply in chat with just: the Status line and the report path.
