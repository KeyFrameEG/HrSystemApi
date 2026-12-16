# P3-A10: Assets

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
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
3. **Endpoints** (`HrAsset.Manage`): `POST Assets/GetAssets`, `POST Assets/SaveAsset`, `POST Assets/GetAssignments` (handed, returned), `POST Assets/Assign`, `POST Assets/Return`.

## Checks

- [x] An asset cannot be handed to two employees at once: the second hand-over is 409 "The asset is already with an employee. Record its return before handing it again." and the database holds one open assignment; the unique index on the open assignment refuses two hand-overs at the same moment with the same 409.
- [x] Returning sets the date and closes the assignment: the return keeps its date, condition, and proof; returning again is 409, a return before the hand-over or in the future is 400; the asset can then be handed again and its history stays.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the `NU1903` AutoMapper and the `NU1902` Identity warnings only); migration `P3A10_Assets` (`Assets`, `AssetAssignments`).
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: `Assets/GetAssets`, `SaveAsset`, `GetAssignments`, `Assign`, `Return`, and `openAssets` in `Employees/GetEmployeeById`; 12 new keys in both files; no new permission (`HrAsset.Manage` exists).

**Tests:** runtime checks on the API: p3a10 45/45; regression p3a9 57/57, p3a8 77/77, p3a7 54/54, p3a6 67/67, p3a5 77/77, p3a4 94/94, p3a3 69/69, p3a2 77/77, p3a1 56/56, p2a4 91/91, p2a3 87/87, p2a2 97/97, p2a1 87/87, smoke 12/12; xUnit 40/40.

**Decisions:**
- **`GetAssets` added** to the endpoints: the screen lists the assets and the hand-over form needs the available ones; `SaveAsset` adds and edits them, and `Assign` takes an `assetId`.
- **Who receives an asset:** an employee in scope and in service (onboarding, probation, active, suspended), never oneself (409, like every change to one's own file). A return is recorded for any employee in scope, a leaving one too, so the clearance (P6-A2) can close.
- **Proof:** optional on both the hand-over and the return (a signed paper scanned, the document file kinds), in the new `EmployeeAssets` file area; it opens for the employee and for `HrAsset.Manage` in scope.
- **The employee file lists the open assets** (`openAssets`) for everyone who opens it: the screen shows the "العهد" card, and the employee sees what they hold.
- **The holder's name** in the asset list is given only when the user sees that employee; `isHanded` is always given, so an asset with someone outside the scope is not handed again.
- **Serials** are unique when given; an asset with an employee is not deactivated (409).

**Notes for the next parts:**
- P6-A2 (clearance): an open assignment (`ReturnedOn` empty) blocks completing the clearance; the return is recorded through `Assets/Return`.
