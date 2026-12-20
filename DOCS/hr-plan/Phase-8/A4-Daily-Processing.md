# P8-A4: Daily attendance processing and board

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P8-A2, P5-A5 |
| Step | S5: My payslip (section 7) |
| Branch | `feature/hr-s5` |
| Screens | ش31 |
| Sources | SRS FR-ATT-05; UI/UX section 18 |

Read `00-General-Plan.md` first.

## Goal

Each employee day gets a processed result from the punches, the shift, leave, and holidays.

## Scope

1. **Processing job** (and `POST Attendance/Process` for a period, `HrAttendance.Manage`) over web and device punches together: first in, last out, break by policy, worked hours, late and early minutes after grace, recorded overtime, status (present, absent, late, early leave, on leave, holiday, weekly off, missing punch).
2. Edge cases with their reason: night shift on a holiday, double punch, in without out (missing punch, not absence, until the policy applies), new employee without a shift, punch of a terminated employee.
3. **Board** `POST Attendance/GetDaily`: filters day, period, company, department, branch, shift, source (web or device), status, within scope; each row returns the source of its first punch (web or the device code) and its deduction (added by P10-A5); **details** `GET Attendance/GetDayDetails`: raw punches with source, corrections, and approvals; the raw punch is distinct from the approved result.
4. A punch that arrives late (P8-A3) processes its day again.

## Checks

- [ ] Each edge case gets its documented status and reason.
- [ ] Re-processing a day gives the same result (idempotent).
- [ ] A manager sees only their scope.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
