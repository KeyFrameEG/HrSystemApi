# P15-A5: Performance metrics into appraisals

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P15-A2 |
| Step | S22: Integration with Done (section 7) |
| Branch | `feature/hr-s22` |
| Screens | ش44 |
| Sources | SRS FR-PRF-02, INT-10 |

Read `00-General-Plan.md` first.

## Goal

Appraisals show task metrics from Done for the cycle period.

## Scope

1. The objective section reads `Kpi/Employee` for the cycle period: completed tasks, on-time rate, overdue, hours, project progress; weights from the template.
2. No data in Done for the period shows "no data", never zero.

## Checks

- [ ] An appraisal shows Done's metrics for the cycle period.
- [ ] An employee without Done data shows "no data".
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
