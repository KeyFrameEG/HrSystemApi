# P4-A5: My HR

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P4-A2, P5-A3 |
| Step | S1: My HR (section 7) |
| Branch | `feature/hr-s1` |
| Screens | ش16 (My HR) |
| Sources | SRS FR-ESS-01, FR-ESS-06; UI/UX section 11 |

Read `00-General-Plan.md` first.

## Goal

Every employee has one page with their HR summary.

## Scope

1. **My HR** `GET SelfService/GetMyHr`: job summary and manager, leave balance ("under review" when not computed, never zero), open requests, documents to complete, latest published payslip (when payroll is enabled), assets handed, current appraisal (when enabled), quick actions allowed for the user.
2. Sections of disabled phases are not returned.

## Checks

- [ ] A new employee without a computed balance sees "under review", not zero.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
