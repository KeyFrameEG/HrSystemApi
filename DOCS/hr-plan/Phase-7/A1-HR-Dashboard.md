# P7-A1: HR dashboard

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P6-A1, P8-A4, P10-A2 |
| Step | S8: HR dashboard (section 7) |
| Branch | `feature/hr-s8` |
| Screens | ش01 |
| Sources | SRS FR-RPT-01; UI/UX section 5 |

Read `00-General-Plan.md` first.

## Goal

HR and managers see what needs action today within their scope.

## Scope

1. `POST Dashboard/GetHrDashboard` (`HrDashboard.View`) with period, company, sector, department, location filters within scope.
2. **Indicators:** active employees and distribution by department, new hires (last 90 days), leavers, on leave today, pending requests, expiring documents, probation and contract ends; attendance % only when Phase 8 is enabled; payroll cost only with `HrPayroll.View`, in the system currency, in total and per company and country.
3. Each indicator returns its measured period and last update; "no data" (for example turnover with less than 12 months of data) differs from zero.
4. Each indicator returns the filter that opens its list.

## Checks

- [ ] A manager's numbers cover only their scope.
- [ ] Payroll cost is absent without the permission; the total across companies equals the sum of the companies.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
