# P7-A2: Core reports and KPI definitions (release 1)

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P7-A1 |
| Step | S20: Reports (section 7) |
| Branch | `feature/hr-s20` |
| Screens | ش48 |
| Sources | SRS FR-RPT-02, 03; UI/UX section 26 |

Read `00-General-Plan.md` first.

## Goal

The release 1 reports run with their filters, return their criteria, and respect scope and field groups.

## Scope

1. **Catalogue** `GET Reports/GetCatalogue`: reports by area with purpose and data scope, only those the user may run.
2. **Release 1 reports:** headcount by department, headcount movement (hires, leavers, transfers), document expiry, leave balances, leave taken, employee list.
3. **Filters:** period, company, sector, department, location, employee, within scope; each result returns the criteria used, last update, and currency; the frontend exports to Excel and PDF from the data.
4. **KPI definitions** returned with the reports as proposals waiting for HR approval (headcount, turnover, attendance %, utilization, project cost).

## Checks

- [ ] Each report respects scope and field groups.
- [ ] The criteria are returned with every result.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
