# P15-A2: Done users in HR and the account link

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P15-A1 |
| Step | S22: Integration with Done (section 7) |
| Branch | `feature/hr-s22` |
| Screens | Users, ش02 |
| Sources | SRS 6.4 (migration), FR-EMP-01; general plan section 2.3 |

Read `00-General-Plan.md` first.

## Goal

Done's users exist in HR as linked employees, so their performance can come from Done.

## Scope

1. **Import** Done users (except clients and suppliers) as draft employee files for HR review, with their Done user id; existing HR employees are matched by email or code before creating anything (no duplicates).
2. **Link** (`DoneLink`): separate accounts (decision 2026-12-06): the HR user or employee is linked to the Done user by employee code or email; shown in the users screen (`doneLink`).
3. **Ongoing sync** of new Done users as drafts (scheduled or on demand).
4. **Single sign-on** is a later decision and is not needed for the system to work; it is not part of this part.

## Checks

- [ ] Importing twice creates no duplicates.
- [ ] A Done client or supplier never becomes an employee.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
