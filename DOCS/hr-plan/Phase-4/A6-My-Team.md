# P4-A6: My team

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P4-A3, P5-A5 |
| Step | S6: My team (section 7) |
| Branch | `feature/hr-s6` |
| Screens | ش16 (My team) |
| Sources | SRS FR-ESS-01, FR-ESS-06; UI/UX section 11 |

Read `00-General-Plan.md` first.

## Goal

Line managers, department heads and sector heads have a view of their team.

## Scope

1. **My team** `GET SelfService/GetMyTeam`: for line managers, department heads, sector heads: attendance today (when enabled), on leave, pending requests, appraisal status; no medical reasons or attachments on team cards.
2. Sections of disabled phases are not returned.

## Checks

- [ ] A manager sees only their team, and a user with no team gets an empty team view.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
