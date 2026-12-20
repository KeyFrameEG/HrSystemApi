# P8-A6: Overtime

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P8-A4, P4-A3 |
| Step | S5: My payslip (section 7) |
| Branch | `feature/hr-s5` |
| Screens | ش34 |
| Sources | SRS FR-ATT-09; UI/UX section 19 |

Read `00-General-Plan.md` first.

## Goal

Recorded overtime and approved overtime are separate, and only approved overtime reaches payroll.

## Scope

1. **Recorded** overtime comes from processing (P8-A4). **Approved** overtime comes from an overtime request: employee, date, hours or period, reason, project or cost center, attachment.
2. `POST Overtime/Request` runs the overtime workflow (condition example: more than 10 hours adds the sector head); `POST Overtime/GetAll` within scope shows recorded, approved, and status (pending, approved, included in payroll month).
3. Rate multipliers and hour limits are payroll rules in the country settings (P10-A3), not values in code.

## Checks

- [ ] Recorded overtime without a request is shown as recorded only.
- [ ] Approved overtime is marked as included when a payroll run uses it.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
