# P3-A1: Employee entity, scope, field groups, employee code

| Item | Value |
|---|---|
| Status | In Progress |
| Owner | Mustafa |
| Depends on | Phase 2 |
| Branch | `feature/hr-p3` |
| Screens | Base for ش02 to ش05 |
| Sources | SRS FR-EMP-02 to 04, SEC-01, SEC-02; UI/UX sections 3, 5; plan section 2.11 |

Read `00-General-Plan.md` first.

## Goal

The employee record exists with its effective-dated job data, and every read goes through the scope and field rules.

## Scope

1. **Employee:** user (optional until linked), employee code (unique, kept when transferred), names in both languages, gender, birth date, nationality, marital status, religion (only if a policy needs it), personal email and phone, service status, daily availability (computed), hire date, probation end.
2. **EmployeeJobRecord** (effective-dated): company, branch (location), department, position, grade, line manager, employment type, cost center, effective from and to, reason, change type.
3. **EmployeeStatusHistory:** status, effective date, reason.
4. **Employee code:** generated from the pattern in settings (for example `EMP-{0000}`), one sequence for all companies, reviewable by an authorized user, never reused.
5. **`EmployeeScope`** (section 4.3) in `BLL/Infrastructure/EmployeeScope.cs`: `Employees(uow)` and `CanView(id)` with the same conditions, as one SQL query, including the reporting chain and department and sector heads.
6. **Field groups** (section 4.5): one mapper step that removes groups the user may not see, and logs sensitive views (P1-A9).
7. Set the head employee fields of sectors and departments (P2-A1, P2-A2) to the employee entity, and add them to the sector and department endpoints (the prototype shows "مدير القطاع" and "الرئيس"). Count employees where P2-A1 and P2-A2 return zero: `employeeCount` in `GetCompanies`, `GetSectors`, `GetDepartments`, and the `GetDepartmentTree` nodes, and `employees` with an `Employees` blocker in `IOrgImpact` (company, sector, and department impact), so a record with employees is not deactivated. The cost center of a job record is suggested from the department and must be of the record's company.
8. **Positions (P2-A3):** count holders from the job records in force: `currentHeadcount` and `vacantCount` (approved minus holders, never below zero) in `GetPositions`, and `vacantCount` in the `GetDepartmentTree` nodes (it sums the approved headcount until then). A job record takes only an active position, and its grade is suggested from the position. Filling a position beyond its approved headcount, or lowering `approvedHeadcount` below the holders, follows `Org.HeadcountOverflow`: `Warn` saves with a warning, `Block` refuses (409). A position with holders is not deactivated (blocker with the holders) and does not move to another company's department. Account creation offers the position's suggested role; it is never granted without the user choosing it.

9. **Company and country:** the department and the branch of a job record must belong to its company. `IEmployeeCountry.CountryOn(employeeId, date)` returns the country of the employee's branch on a date; every country rule (leave, holidays, weekly off days, payroll, bank) reads it, so a transfer to a branch in another country changes the rules from its effective date. Employee lists take the optional `companyId` filter (P2-A1). A job record takes only an active branch (P2-A4). Count the employees in service per branch in `employeeCount` of `Org/GetLocations`; a branch with employees is not deactivated (409 from `SetLocationActive` with the holders as an `Employees` blocker, and a `GetLocationImpact` like the other records), and `Employees` joins the company impact.
10. **Arabic name search** (plan section 5.3): one normalizer in `Helper` and a stored normalized column for the Arabic and English names, filled on every save. Employees use it from the start. The users list (P1-A5) moves to it here, and the migration fills the column for the users that exist.

## Rules

- Every later part that reads employee data starts from `EmployeeScope`.

## Checks

- [ ] Scope matrix with seeded data: the employee, the line manager, the manager above, the department head, the sector head, a `ViewAll` holder, and an unrelated user, each sees exactly the expected employees.
- [ ] The same rule gives the same result in a list and a single read.
- [ ] A job record with a department or branch of another company is refused; the country follows the branch on each date.
- [ ] Searching "احمد" finds "أحمد", "مني" finds "منى", and "فاطمه" finds "فاطمة", and the other way round, for employees and in `Users/GetUsers`, including users created before the migration.
- [ ] Field groups are removed for users without the permission, and a sensitive view is logged.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
