# P14-A1: Remaining reports

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | Phases 11, 12 |
| Branch | `feature/hr-p14` |
| Screens | ش48 |
| Sources | SRS FR-RPT-02, 05; UI/UX section 26 |

Read `00-General-Plan.md` first.

## Goal

Time, payroll, and utilization reports complete the catalogue.

## Scope

1. Reports: attendance detail and summary, overtime, time utilization (approved task hours / available attendance hours, zero denominator handled), payroll register, payroll variance, social insurance, end-of-service liability.
2. Payroll reports need `HrReports.Payroll`; all reports follow scope and field groups and return criteria, last update, and currency.

## Checks

- [ ] A user without `HrReports.Payroll` gets 403 on payroll reports.
- [ ] Utilization with no attendance hours returns "no data", not an error.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
