# P1-A4: Dynamic permissions, system roles, and the roles screen

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
| Depends on | P1-A3 |
| Branch | `feature/hr-p1` |
| Screens | Users and permissions (roles tab, who sees what) |
| Sources | SRS 7.1, UI/UX section 3 |

Read `00-General-Plan.md` first.

## Goal

Every permission of section 4.2 exists, the system roles have their default permissions, and the admin manages roles from the screen.

## Scope

1. **Permissions** as `Module.Action` claims, declared in `Permission` partial classes (one per area) like Done, with one policy per permission and `AccessRules` (`IsSystemAdmin()`, `HasAnyPermission(...)`, `Forbidden(localizer)`) for endpoints that accept more than one permission.
2. **Names on screen:** each permission has an Arabic and an English name and a group (seeded like Done's `ClaimsArAndEn`).
3. **System roles** (section 4.1) with `IsSystem = true`; default permissions (section 4.4) granted once only, in the run that creates the role.
4. **Endpoints** (`HrRoles.Manage`): `GET Roles/GetRoles`, `GET Roles/GetPermissions` (grouped, with names), `POST Roles/AddRole`, `POST Roles/EditRole`, `POST Roles/SetRolePermissions`, `POST Roles/DeleteRole` (not for system roles, not for a role with users).
5. **403 handling** like Done's `PermissionResultHandler`: always the same body.
6. **Who sees what:** `GET Roles/GetFieldAccessMatrix` returns section 4.5 as data for the prototype's "من يرى ماذا" tab (read only).
7. Permissions of later parts are added by those parts, with their names, in the same pattern.

## Rules

- No role name in any condition; only permissions and relationships.

## Checks

- [x] Every permission of section 4.2 that exists so far is seeded once with both names; a second run adds nothing: all 54 permissions of section 4.2 in 14 groups, each with an Arabic and an English name (`GetPermissions`); the first start granted 130 defaults (System Admin 54, HR Manager 38, HR Specialist 18, Payroll Officer 14, Finance Approver 6, Employee 0), each list compared with section 4.4 written out separately in the test; the third start added nothing (same counts of permissions, grants, and roles). A name changed in the database came back from the catalog on the next start.
- [x] A permission removed from a system role does not come back after a restart: `HrSettings.Manage` removed from HR Manager stayed removed after two restarts. A permission deleted from the database to act as one added by a later part was granted on the next start to System Admin, Payroll Officer, and Finance Approver only (its defaults), 3 grants.
- [x] A role created from the screen gets only what the admin gives it; a system role cannot be deleted: `AddRole` with two keys (one in other letter case, one repeated) created a role with exactly those two in their stored spelling and 0 users; `DeleteRole` answers 409 for a system role and for a role with users, and deletes an unused role with its grants. A taken Arabic or English name answers 409, an unknown permission 400 `errors.permissions`, an unknown id 404. System Admin's list cannot be changed (409).
- [x] An endpoint without its permission answers 403 with the standard body: a user with no role got 403 on `GetRoles`, `GetFieldAccessMatrix`, and `AddRole` with exactly `{ isDone: false, message: "You do not have permission to perform this action.", data: null, outId: 0, totalCount: null, statusCode: 6 }` (Arabic with `Accept-Language: ar`); without a token the answer stays 401 `statusCode` 5.
- [x] Changing a role's permissions ends the sessions of its users: after `SetRolePermissions` the user's old token answered 401 while the admin (not in the role) kept working; after a new login the granted `HrRoles.Manage` opened `GetRoles` (200). Saving the same list again changes nothing and ends no session.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the 12 `NU1903` AutoMapper warnings only); `has-pending-model-changes`: no changes.
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: the 7 `Roles` endpoints and the 403 refusal are documented; 27 new keys in both files (61 each); the 54 permissions and 14 groups have both names, and the seeder refuses to start if a key of `Permission` has no names.

Runtime checks: 58 of 58 on a throwaway database created by the start itself (three starts: fresh, restart, restart; database removed); on `DoneHR_Dev` the start applied `P1A4_Permissions`, created the five missing system roles, and gave the existing admin all 54 permissions. The logs of the four starts have no error, token, or password.

**Notes for the next parts:**
- All 54 permissions of section 4.2 are seeded now (the roles screen shows them all). A later part adds only a permission that is not in section 4.2: a constant in `Helper/Auth/Permission.cs` and an entry with names and default roles in `DAL/Seeder/PermissionCatalog.cs`; the next start grants it to System Admin and its default roles once.
- Protect an endpoint with `[Authorize(Permission.Area.Action)]`: every key is a policy. For "any of several permissions" use `User.HasAnyPermission(...)` / `User.IsSystemAdmin()` (`API/Services/AccessRules.cs`) and throw `ForbiddenException`: the same 403 body as a policy.
- A role created from the screen has `Name` = its id; only system roles have a readable `Name` (their `SystemKey`), so the token's `role` claim of a custom role is its id.
- Role names (`NameAr`, `NameEn`) are unique; system roles can be renamed on screen, their `SystemKey` never changes.
- P1-A5: give or take a user's roles through `ISessionRevocation.RevokeUserAsync`, and return the new user id in `data`.
