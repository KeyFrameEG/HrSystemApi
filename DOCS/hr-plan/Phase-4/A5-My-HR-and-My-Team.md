# P4-A5: My HR and My team

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P4-A2 |
| Branch | `feature/hr-p4` |
| Screens | ش16 |
| Sources | SRS FR-ESS-01, FR-ESS-06; UI/UX section 11 |

Read `00-General-Plan.md` first.

## Goal

Every employee has one page with their HR summary, and managers have a team view.

## Scope

1. **My HR** `GET SelfService/GetMyHr`: job summary and manager, leave balance ("under review" when not computed, never zero), open requests, documents to complete, latest published payslip (when payroll is enabled), assets handed, current appraisal (when enabled), quick actions allowed for the user.
2. **My team** `GET SelfService/GetMyTeam`: for line managers, department heads, sector heads: attendance today (when enabled), on leave, pending requests, appraisal status; no medical reasons or attachments on team cards.
3. Sections of disabled phases are not returned.

## Checks

- [ ] A new employee without a computed balance sees "under review", not zero.
- [ ] A manager sees only their team, and a user with no team gets an empty team view.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
