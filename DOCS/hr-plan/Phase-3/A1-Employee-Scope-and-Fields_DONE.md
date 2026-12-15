# P3-A1: Employee entity, scope, field groups, employee code

| Item | Value |
|---|---|
| Status | Done |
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

- [x] Scope matrix with seeded data: the employee, the line manager, the manager above, the department head, the sector head, a `ViewAll` holder, and an unrelated user, each sees exactly the expected employees. `DoneHR/Tests` `EmployeeScopeTests`: the employee sees only themself; the line manager themself and the employee; the manager above (in another sector) the chain under them; the department head their department and its sub-department; the sector head every department of the sector; the unrelated user only themself (their record in the head's department that ended yesterday is not counted); a user without a file nobody; `HrEmployee.ViewAll` and System Admin everyone; `HrEmployee.List` alone widens nothing; no signed-in user sees nobody.
- [x] The same rule gives the same result in a list and a single read: every case compares `Employees()` with `CanViewAsync` over every employee, and they match.
- [x] A job record with a department or branch of another company is refused; the country follows the branch on each date: `JobRecordRules` answers 400 on `departmentId` "Choose a department of the chosen company.", `locationId` "Choose a branch of the chosen company.", `positionId` "Choose a position of the chosen department.", and `managerEmployeeId` (the employee themself) at once; a record inside its company passes. `IEmployeeCountry`: no country before the first record, `EG` on the last day in Cairo, `SA` from the first day in Riyadh.
- [x] Searching "احمد" finds "أحمد", "مني" finds "منى", and "فاطمه" finds "فاطمة", and the other way round, for employees and in `Users/GetUsers`, including users created before the migration: the six searches in `Users/GetUsers` on the API; a user whose search column was emptied is not found until the next start, when the seeder fills it, and then is found; the user name and email still match; `SearchTextTests` (the three pairs both ways, إ, آ, diacritics, case and spaces) and an employee's search column filled on every save (the employee search endpoint comes with the directory, P3-A3).
- [x] Field groups are removed for users without the permission, and a sensitive view is logged: `FieldGroupFilterTests`: the employee keeps their own identity and bank (both logged) but not the hourly cost; a line manager keeps the job data only (nothing logged); `HrEmployee.ViewSensitive` opens identity and bank (logged), `HrPayroll.View` bank only, `HrCostRate.View` the hourly cost (not logged); a shown group without a value is not logged.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the 12 `NU1903` AutoMapper warnings only); migration `P3A1_Employees` (tables `Employees`, `EmployeeJobRecords`, `EmployeeStatusHistories`, the sequence `EmployeeCodeNumbers`, the function `dbo.ScopedEmployeeIds`, `AspNetUsers.SearchName`, and the employee foreign keys of users, sector managers, and department heads); `has-pending-model-changes`: "No changes have been made to the model since the last migration."
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: `GetLocationImpact` is new, and the changes of 21 endpoints are written there (heads, employee counts, `Employees` blockers, position holders, `LinkEmployee`, the user search), with the rules "Employee counts" and "Heads"; 18 new keys in both files (249 each); no new permission.

**Tests:** `DoneHR/Tests` (xUnit, new in this part) 36 of 36 on a new database built by the migrations and dropped after (`DONEHR_TEST_SQL`, plan section 5.3). Runtime checks on the API: 56 of 56 over two starts on a throwaway database (removed after), with employees added by SQL: the employee counts of companies, sectors, departments, the tree, branches, and positions (a terminated employee, a record that ended yesterday, and one that starts tomorrow are not counted); heads (in service of the company; another company, terminated, ended, future, unknown, and `0` refused; returned by sectors, departments, and the tree; an unchanged head kept after leaving service); the company, sector, department, and branch impacts and their `Employees` blockers; `GetLocationImpact` (404, 400); a branch, a department, and a position with holders not deactivated; a position with holders moving only inside its company; lowering the headcount below the holders with `Warn` (saved with the warning, vacant never below zero) and `Block` (409, unchanged); `LinkEmployee` (link, again, both 409s, 404, six links of one file at once: one 200 and five 409); the user search; the phase switch; the migration, the function, and the sequence after a restart. The P2-A4 checks still pass, 91 of 91, P2-A3 87 of 87, P2-A2 97 of 97, P2-A1 87 of 87, and the phase 1 smoke checks 12 of 12. The API log has no error.

**Decisions:**
- **The scope is one SQL function** (`dbo.ScopedEmployeeIds(userId, day)`, an inline function with recursive parts for the reporting chain and the sub-departments), mapped in EF, so `Employees()` stays one query and `CanViewAsync` is the same query for one id. A depth limit of 50 keeps a reporting loop in bad data from failing every query. `HrEmployee.List` is a page permission, not a scope: it widens nothing.
- **"In service"** is Onboarding, Probation, Active, or Suspended, with the job record in force today. Counts, heads, and holders all use the one query (`EmployeeQueries.InForce`).
- **The account points to the file** (`AspNetUsers.EmployeeId`, unique, now a foreign key); the employee has no user column, so the link has one source of truth.
- **One sequence** (`EmployeeCodeNumbers`) numbers the codes of every company; a number is taken when it is read, so codes are never repeated or reused, and a code typed by hand is skipped.
- **Field groups are marked on view model properties** (`[FieldGroup("Identity")]`) and applied by one step (`IFieldGroupFilter`): a hidden group becomes null, and a shown logged group with a value writes one row to the sensitive view log. The rules are the matrix of the "who sees what" tab, now with the owner's right (`OwnerSees`).
- **A head is checked only when it changes**, like the other kept references of the organization records.
- **Lowering a position's headcount below its holders** follows `Org.HeadcountOverflow` in `EditPosition` now; hiring beyond it uses the same rule (`IHeadcountRule`) in P3-A2.
- **Searching names** goes through a stored, normalized column (`SearchName`, both names) filled by the `Context` on every save, for users and employees; users made before it get it from the seeder on the next start.
- **Automated tests** start here (`DoneHR/Tests`), for rules that have no endpoint of their own yet; the connection comes from an environment variable, never a file.

**Notes for the next parts:**
- P3-A2 (create employee): take the code from `IEmployeeCodes.NextAsync`, check the job record with `IJobRecordRules` and the position's headcount with `IHeadcountRule` (holders plus one), suggest the grade from the position, write the first `EmployeeStatusHistory` row, and link or create the account (`AspNetUsers.EmployeeId`).
- P3-A3 and P3-A4 (directory and file): start every read from `IEmployeeScope.Employees()`, search with `SearchText.Normalize` against `Employees.SearchName`, and pass every view model with employee data through `IFieldGroupFilter`. The head pickers of sectors and departments use the directory list.
- The sensitive view log names the group by its matrix key (`Identity`, `Bank`, `Salary`); the contract's `SalaryPackage` and `Payslip` for `GetSensitiveViews` are settled when salary data comes (P10, P11).
- Daily availability (on leave, offboarding) is computed by the parts that hold leave and offboarding (P5, P6).
