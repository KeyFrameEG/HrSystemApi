# P11-A7: Project labour cost

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P11-A3, Phase 9 |
| Step | S14: Project cost (section 7) |
| Branch | `feature/hr-s14` |
| Screens | ش42 (تكلفة المشروعات) |
| Sources | SRS FR-PAY-11, BR-06; UI/UX section 23 |

Read `00-General-Plan.md` first.

## Goal

Project cost is approved hours times the cost rate effective on each work date, in the system currency.

## Scope

1. Monthly allocation: approved timesheet hours per employee and project x the cost rate effective on the work date (BR-06); a rate change mid-period gives two lines.
2. `POST Payroll/GetProjectCost`: per project and period, per employee or grouped by department by scope; a project manager gets the total of their project only, never the rate or salary.
3. Hours approved later create a cost adjustment in the affected period (decision by finance).
4. One system currency: employees of branches in different countries add up in one project total.

## Checks

- [ ] A rate change mid-month gives the cost per period correctly.
- [ ] A project manager sees only the total.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
