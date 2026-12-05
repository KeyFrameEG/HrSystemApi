# P1-A4: Dynamic permissions, system roles, and the roles screen

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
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

- [ ] Every permission of section 4.2 that exists so far is seeded once with both names; a second run adds nothing.
- [ ] A permission removed from a system role does not come back after a restart.
- [ ] A role created from the screen gets only what the admin gives it; a system role cannot be deleted.
- [ ] An endpoint without its permission answers 403 with the standard body.
- [ ] Changing a role's permissions ends the sessions of its users.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
