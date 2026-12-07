# P8-A3: Punch import from devices and CSV

| Item | Value |
|---|---|
| Status | Deferred |
| Owner | - |
| Depends on | P8-A2 |
| Branch | `feature/hr-p8` |
| Screens | ش31 (استيراد حركات) |
| Sources | SRS FR-ATT-04; UI/UX section 18 |

Read `00-General-Plan.md` first.

**Deferred (decision 2026-12-06):** biometric devices wait until they are discussed with Eng. Zaro. This part is not in the current scope and has no hours in the estimate; do not start it. The scope below is kept for reference.

## Goal

Punches from attendance devices or files are imported with a preview, employee matching, and duplicate detection.

## Scope

1. `POST Attendance/ImportPunches` (CSV upload, `HrAttendance.Manage`) and `POST Attendance/Punches` (device integration with an API key per device).
2. Steps: source, period, preview, employee matching (by code or device user id), duplicates and unknown records reported, result; an import is never completed silently when some employees cannot be matched.
3. Devices and import formats are a business decision; the CSV columns are documented in `API-Contract.md`.

## Checks

- [ ] A file with an unknown employee imports the known rows and reports the unknown.
- [ ] Importing the same file twice creates no duplicate punches.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
