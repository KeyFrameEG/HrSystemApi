# P9-A1: Local projects and the weekly timesheet

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P8-A4 |
| Step | S12: Timesheets (section 7) |
| Branch | `feature/hr-s12` |
| Screens | ش35 |
| Sources | SRS FR-ATT-07; UI/UX section 20 |

Read `00-General-Plan.md` first.

## Goal

Employees fill a weekly timesheet by project and task, entered by hand until Done fills it.

## Scope

1. **Project** (local reference): name, code, project manager (employee), active, `externalId` (Done project id, filled in P15-A4). Managed by `HrSettings.Manage` until integration.
2. **Timesheet** per employee and week: status (draft, submitted, approved, returned); **lines:** project, task text (or `externalTaskId` later), day, hours, line status per project.
3. `GET Timesheets/GetWeek?employeeId=&week=`, `POST Timesheets/SaveLines` (draft only), moving between weeks keeps the context.
4. Hours are entered by hand before integration; after P15-A4 they come from Done tasks and cannot be edited in two places (a setting chooses the source of truth).

## Checks

- [ ] Totals per project, per day, and per week are correct.
- [ ] A submitted timesheet cannot be edited.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
