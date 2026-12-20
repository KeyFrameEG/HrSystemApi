# P6-A1: Offboarding cases and last day

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P4-A3, P5-A5 |
| Step | S8: HR dashboard (section 7) |
| Branch | `feature/hr-s8` |
| Screens | ش27, ش28 (تفاصيل المغادرة) |
| Sources | SRS FR-OFF-01; UI/UX section 17 |

Read `00-General-Plan.md` first.

## Goal

Resignations and terminations become offboarding cases with an approved last day.

## Scope

1. **Case:** employee, type (resignation, termination), reason (lookup), submission date, notice days, proposed last day, approved last day, status (submitted, under review, approved, clearance, ready to close, closed).
2. **Sources:** an approved resignation request (P4-A2) opens a case; HR opens a termination with `HrOffboarding.Manage`.
3. Withdrawing a resignation or cancelling a termination before closing needs the permission and a reason; it never undoes handovers automatically.
4. **Endpoints:** `POST Offboarding/GetCases` (name, code, department, type, submission, last day, clearance status, completion %), `POST Offboarding/OpenCase`, `POST Offboarding/ApproveLastDay`, `GET Offboarding/GetCase`, `POST Offboarding/Withdraw`.
5. The employee shows the "offboarding in progress" availability badge.

## Checks

- [ ] An approved resignation opens exactly one case.
- [ ] The approved last day can differ from the proposed one, with a reason.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
