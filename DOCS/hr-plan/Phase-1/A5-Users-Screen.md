# P1-A5: Users screen

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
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

- [ ] Add, edit, deactivate, and set roles work, with validation messages in both languages.
- [ ] The last System Admin cannot be deactivated.
- [ ] Without `HrUsers.Manage`: 403 on every endpoint.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
