# P15-A1: Integration contract and the Done side endpoints

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | Phase 14 |
| Step | S22: Integration with Done (section 7) |
| Branch | `feature/hr-s22` |
| Screens | - |
| Sources | SRS section 4, 8.3; general plan section 2.2 |

Read `00-General-Plan.md` first.

## Goal

Both systems agree on the integration contract, and Done exposes what HR needs.

## Scope

1. **Contract document** in `DOCS/hr-plan/Integration-Contract.md`: each data point of section 2.2, direction, trigger (pull, push, scheduled), and error handling.
2. **Service authentication** between the systems (client credentials or an API key per installation, stored in configuration, never in code).
3. **Done side** (a separate branch in `PixelDone_API`, following its own rules): `Tasks/GetUserHours?userId&from&to`, `Tasks/GetOpenTasksForUser?userId&from&to`, `Kpi/Employee?userId&from&to`, `UserAccount/ReassignUser`, deactivate user, list projects and managers, create a task, and accept the cost rate and availability push. Today Done stores task hours as one text field per task (`Tasks.TaskHours`), so per-day hours need a change on the Done side first.
4. **Integration settings** in HR: enabled flag, Done base URL, credentials reference; with the flag off nothing calls Done.
5. `DoneSyncLog` for every call (direction, data point, result).

## Checks

- [ ] The contract is approved by the senior and the Done team.
- [ ] With integration disabled, no HR endpoint calls Done.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
