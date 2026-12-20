# P15-A4: Projects and task hours into timesheets

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P15-A2 |
| Step | S22: Integration with Done (section 7) |
| Branch | `feature/hr-s22` |
| Screens | ش35 |
| Sources | SRS FR-ATT-07, INT-08 |

Read `00-General-Plan.md` first.

## Goal

Timesheets fill from Done task hours, and projects come from Done.

## Scope

1. Sync Done projects and their managers into the local `Project` table (`externalId`).
2. The weekly timesheet pre-fills from `GetUserHours`; with Done as the source of truth, the lines are read only in HR (setting).

## Checks

- [ ] A week with Done hours pre-fills the same totals per project.
- [ ] Changing hours in Done updates a draft timesheet, never an approved one.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
