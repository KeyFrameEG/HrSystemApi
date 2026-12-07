# P1-A5: Users screen

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
| Depends on | P1-A4 |
| Branch | `feature/hr-p1` |
| Screens | Users and permissions (users tab) |
| Sources | Prototype screen "المستخدمون والصلاحيات", section 2.3 |

Read `00-General-Plan.md` first.

## Goal

The admin manages HR-only users and employee accounts from the users screen.

## Scope

1. **Endpoints** (`HrUsers.Manage`): `POST Users/GetUsers` (search, role, active, linked or not to an employee, paging), `GET Users/GetUserById`, `POST Users/AddUser`, `POST Users/EditUser`, `POST Users/SetActive`, `POST Users/SetRoles`, `POST Users/LinkEmployee` (used after P3-A1; until then returns NotFound for the employee).
2. A user may have no employee file (HR-only user). A user is linked to at most one active employee file (BR-01).
3. The list returns the user, email, roles, linked employee code, active state, and a placeholder `doneLink` field (empty until Phase 15).
4. Deactivating a user ends their sessions; users are never deleted.
5. A user cannot deactivate themself or remove their own `HrUsers.Manage`, so the system never loses its last admin.

## Checks

- [x] Add, edit, deactivate, and set roles work, with validation messages in both languages: `AddUser` returns the new id in `data` and the user logs in by user name or email with the given roles; empty fields answer 400 "This field is required." / "هذا الحقل مطلوب." per field, the password rules come back under `errors.password` in the request language, a user name with `@` and an invalid email are field errors, a taken user name or email 409, an unknown role 400 `errors.roleIds`. `EditUser` saves email, names and language (the user name stays) and ends no session. Deactivating ends the user's token at once (401) and refuses the login; activating lets them in again; the same state again changes nothing. `SetRoles` ends the user's session and the next login carries the new roles; the same list (any order, repeats) changes nothing. `GetUsers` searches, filters by role, active and linked, pages and sorts; `GetUserById` answers 404 for an unknown id.
- [x] The last System Admin cannot be deactivated: the System Admin cannot deactivate themself (409 "You cannot deactivate your own account."), and removing their own System Admin role answers 409 "The system must keep at least one active System Admin." while no other active System Admin exists (an inactive one does not count). Two System Admins deactivating each other at the same moment: one request succeeded, the other was refused, one active System Admin stayed (the check runs under a database lock). A user holding `HrUsers.Manage` without being System Admin got 403 on adding a System Admin, giving the role (to someone else or themself), and editing, deactivating, or changing the roles of a System Admin; nothing changed. Taking away one's own `HrUsers.Manage` answers 409 from the users screen and from the roles screen, and is allowed when another of the user's roles keeps it.
- [x] Without `HrUsers.Manage`: 403 on every endpoint: a user with no role and an HR Manager got 403 with the standard body (statusCode 6) on all 7 endpoints, Arabic with `Accept-Language: ar`; without a token 401.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the 12 `NU1903` AutoMapper warnings only); `has-pending-model-changes`: no changes (no migration in this part).
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: the 7 `Users` endpoints are documented and `SetRolePermissions` got its new 409; 10 new keys in both files (71 each) and `InvalidUserName` now says the user name has no `@`; no new permission.

Runtime checks: 82 of 82 on a throwaway database (removed after), the 58 checks of P1-A4 still pass, and a read-only check on `DoneHR_Dev` (list, details, admin's role) passed. The logs have no error, token, or password.

**Notes for the next parts:**
- P3-A1: `LinkEmployee` answers 404 for the employee until the employee table exists; it then links the user (BR-01: the unique index on `AspNetUsers.EmployeeId` is already there), gives the `Employee` role, and fills `employeeCode` in `UserVM` (now always `null`). `doneLink` stays `null` until Phase 15.
- A user name has no `@` (Identity's allowed characters in `Program.cs`), so the login box finds a user by user name or by email without ambiguity.
- Added in P1-A6: `EmailIndex` is unique, and `AddUser` / `EditUser` answer 409 (not 500) when another request takes the same user name or email at the same moment.
- `ICurrentUser.IsSystemAdmin` reads the token; use it in the BLL where a rule depends on it. `IUnitOfWork.InTransactionAsync` runs work in one transaction.
- Lists take `PagingParameters` in a POST body and return `totalCount`; an unknown `sortBy` answers 400 `errors.sortBy`, `pageSize` is 1 to 100.
