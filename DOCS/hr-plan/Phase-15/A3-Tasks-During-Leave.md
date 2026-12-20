# P15-A3: Tasks during leave and their reassignment

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P15-A2 |
| Step | S22: Integration with Done (section 7) |
| Branch | `feature/hr-s22` |
| Screens | ش21, ش24 |
| Sources | SRS FR-LV-05, FR-LV-07; scenario 3 |

Read `00-General-Plan.md` first.

## Goal

A leave request shows the Done tasks due in its period, and the approver reassigns them in Done.

## Scope

1. The leave request and decision fill the coverage section from `GetOpenTasksForUser` (project, task, due date, owner).
2. The approver picks a new owner per task (not necessarily the leave delegate); reassignment is done in Done by the approver's decision, and each task shows its result; a task already moved shows its current state (no double move).
3. The coverage setting (P5-A5) applies.

## Checks

- [ ] Scenario 3 with Done tasks: 3 tasks shown, reassigned, then the leave approved.
- [ ] A task moved in Done meanwhile is shown as already moved.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
