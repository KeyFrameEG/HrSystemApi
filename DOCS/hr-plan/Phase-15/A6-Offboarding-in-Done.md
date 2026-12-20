# P15-A6: Offboarding: handover in Done and Done account stop

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P15-A2 |
| Step | S22: Integration with Done (section 7) |
| Branch | `feature/hr-s22` |
| Screens | ش28 |
| Sources | SRS FR-OFF-03, 04, BR-05 |

Read `00-General-Plan.md` first.

## Goal

A leaving employee's Done work is handed over, and their Done account stops on the last day.

## Scope

1. The handover tab lists Done open tasks, managed projects, and sectors; the successor is assigned through `ReassignUser` per item, with the result per item.
2. The last-day job (P6-A3) also deactivates the Done account (not deleted); history keeps the name.

## Checks

- [ ] Scenario 8 with Done: tasks handed over, Done account stopped on the last day.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
