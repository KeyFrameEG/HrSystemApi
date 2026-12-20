# P8-A5: Attendance corrections

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P8-A4, P4-A3 |
| Step | S11: Attendance correction (section 7) |
| Branch | `feature/hr-s11` |
| Screens | ش33 |
| Sources | SRS FR-ATT-06; UI/UX section 19 |

Read `00-General-Plan.md` first.

## Goal

Employees request corrections that keep the original punches, and managers approve them.

## Scope

1. `POST Attendance/RequestCorrection`: day or shift, type (missing in, missing out, time change, justify lateness or absence (permission), other approved reason), requested time (next day for night shifts), reason (required), attachment (by setting); the response shows before and after (hours, lateness, status) as expected only.
2. Runs the correction workflow (P4-A1); on approval the day is re-processed with the correction; the original punch stays.
3. A second correction for the same day is refused if the setting forbids it.
4. If the day is inside a published payroll, the effect becomes an adjustment in the next run (P11-A3), never a change to the published payslip.
5. Direct correction by HR with `HrAttendance.Correct`, with a reason.
6. An approved justification (permission) makes the day's attendance deduction an automatic exception, and an approved missing in or out cancels a missing-punch deduction (P10-A5); the raw punch is not touched.

## Checks

- [ ] An approved correction changes the processed day and keeps the raw punch.
- [ ] A correction on a published payroll period creates a pending adjustment.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
