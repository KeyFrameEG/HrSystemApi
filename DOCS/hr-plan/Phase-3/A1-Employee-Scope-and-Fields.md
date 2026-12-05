# P3-A1: Employee entity, scope, field groups, employee code

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | Phase 2 |
| Branch | `feature/hr-p3` |
| Screens | Base for ش02 to ش05 |
| Sources | SRS FR-EMP-02 to 04, SEC-01, SEC-02; UI/UX sections 3, 5 |

Read `00-General-Plan.md` first.

## Goal

The employee record exists with its effective-dated job data, and every read goes through the scope and field rules.

## Scope

1. **Employee:** user (optional until linked), employee code (unique, kept when transferred), names in both languages, gender, birth date, nationality, marital status, religion (only if a policy needs it), personal email and phone, service status, daily availability (computed), hire date, probation end, company.
2. **EmployeeJobRecord** (effective-dated): department, position, grade, line manager, location, employment type, cost center, effective from and to, reason, change type.
3. **EmployeeStatusHistory:** status, effective date, reason.
4. **Employee code:** generated from the pattern in settings (for example `EMP-{0000}`), reviewable by an authorized user, never reused.
5. **`EmployeeScope`** (section 4.3) in `BLL/Infrastructure/EmployeeScope.cs`: `Employees(uow)` and `CanView(id)` with the same conditions, as one SQL query, including the reporting chain and department and sector heads.
6. **Field groups** (section 4.5): one mapper step that removes groups the user may not see, and logs sensitive views (P1-A9).
7. Set the head employee fields of sectors and departments (P2-A1, P2-A2) to the employee entity.

## Rules

- Every later part that reads employee data starts from `EmployeeScope`.

## Checks

- [ ] Scope matrix with seeded data: the employee, the line manager, the manager above, the department head, the sector head, a `ViewAll` holder, and an unrelated user, each sees exactly the expected employees.
- [ ] The same rule gives the same result in a list and a single read.
- [ ] Field groups are removed for users without the permission, and a sensitive view is logged.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
