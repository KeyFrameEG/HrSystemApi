# P3-A10: Assets

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P3-A4 |
| Branch | `feature/hr-p3` |
| Screens | ش10 |
| Sources | SRS FR-EMP-10; UI/UX section 9 |

Read `00-General-Plan.md` first.

## Goal

Company assets handed to employees are tracked until they are returned.

## Scope

1. **Asset:** type (lookup), description, serial or number, active. **AssetAssignment:** employee, asset, handed date, returned date, condition, proof file, status.
2. Open assignments are listed in the employee file and block clearance completion (P6-A2).
3. **Endpoints** (`HrAsset.Manage`): `POST Assets/GetAssignments` (handed, returned), `POST Assets/Assign`, `POST Assets/Return`, `POST Assets/SaveAsset`.

## Checks

- [ ] An asset cannot be handed to two employees at once.
- [ ] Returning sets the date and closes the assignment.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
