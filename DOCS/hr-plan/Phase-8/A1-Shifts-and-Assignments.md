# P8-A1: Shifts and assignments

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P5-A2 |
| Step | S4: Check-in (section 7) |
| Branch | `feature/hr-s4` |
| Screens | ش29 |
| Sources | SRS FR-ATT-01, 02; UI/UX section 18 |

Read `00-General-Plan.md` first.

## Goal

Shifts are defined and assigned to employees or departments with effective dates.

## Scope

1. **Shift:** name, fixed or flexible (required hours within a window), start and end, night shift (ends the next day, shown clearly, never a negative duration), break minutes, grace minutes, weekly off days (overrides the company default).
2. **ShiftAssignment** (effective-dated) to an employee or a department; a conflict with another assignment is reported; whether the employee assignment wins over the department one is a setting.
3. **Check-in policy** per branch (decisions of 2026-12-07): the allowed methods (web and device, device only, web only), with an override per employee; web check-in needs the phone's GPS inside the branch radius. No network rule.
4. A new employee without a shift is reported in the daily board, not treated as absent.
5. **Endpoints** (`HrShift.Manage`): `GET Shifts/GetShifts`, `POST Shifts/SaveShift`, `POST Shifts/GetAssignments`, `POST Shifts/Assign`, `GET Shifts/GetCheckInPolicy`, `POST Shifts/SaveCheckInPolicy`.

## Checks

- [ ] A night shift from 22:00 to 06:00 gives 8 hours, not a negative value.
- [ ] An overlapping assignment is reported.
- [ ] An employee override of the allowed methods wins over the branch policy.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
