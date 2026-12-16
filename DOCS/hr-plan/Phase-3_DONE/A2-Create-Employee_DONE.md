# P3-A2: Create employee

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
| Depends on | P3-A1 |
| Branch | `feature/hr-p3` |
| Screens | ش03 |
| Sources | SRS FR-EMP-01, 03; UI/UX section 6; scenario 1; plan section 2.11 |

Read `00-General-Plan.md` first.

## Goal

HR creates an employee in steps, from a new user or an existing one, without ever duplicating a person.

## Scope

1. **Step 1, the person:** new user (names, work email, phone; creates the user with the `Employee` role) or link an existing user without a file. The account is found by typing its name: `POST Employees/GetAccountPicker` returns the matching active accounts (id, name, and whether each has a file), so a user with `HrEmployee.Add` needs no permission on the users screen. If the user already has a file, the response points to the existing file (scenario 1).
2. **Step 2, job data:** company and branch first (decisions of 2026-12-07), then sector, department, position (linked lists inside the company), line manager (cannot be themself or one of their reports; the top of the structure is an allowed exception with a reason), employment type, hire date, probation end (after hire date; the default length comes from the branch country's settings), grade, cost center (suggested from the department), starting status (Onboarding, Probation, or Active only).
3. **Step 3, first contract:** optional at creation, saved through P3-A8 when it exists (until then, the step stores the contract data on the draft).
4. **Step 4, review and save:** returns the summary (no salary for users without the permission) and saves in one transaction; the employee code is generated on save.
5. **Drafts:** `SaveDraft` keeps an incomplete employee that is not counted as an employee (decision "البيانات الإلزامية عند التعيين": the required fields per step come from settings).
6. **After save:** returns the next actions (complete the file, add a contract, follow onboarding) and triggers the onboarding checklist once (P3-A11), never twice on a retry (idempotency key).
7. **Endpoints:** `POST Employees/GetAccountPicker`, `POST Employees/CheckPerson`, `POST Employees/SaveDraft`, `POST Employees/CreateEmployee`, `GET Employees/GetCreateOptions` (lists for the steps). Permission `HrEmployee.Add`; `HrEmployee.Delete` deletes a draft only.

## Checks

- [x] Scenario 1: an existing user with a file is detected and the existing file is returned: `CheckPerson` with the account returns its `employee` (code, names, status); `CreateEmployee` for that account, or a new account with its email in other letter case, answers 409 "This person already has an employee file. Open the existing file instead of creating a second one." with the file in `data`, in English and Arabic, and nothing is made; the email of an account without a file answers 409 with the account to link.
- [x] The account search finds accounts by part of the name with the Arabic spelling rule (plan section 5.3), marks the ones that have a file, and is refused without `HrEmployee.Add`: `GetAccountPicker` "احمد" finds "أحمد سامي", "مني" finds "منى علي", part of an email works, an inactive account is left out, `employeeId` and `employeeCode` are set for an account with a file; 403 for a user without `HrEmployee.Add`, 400 for an empty search.
- [x] A manager loop and a probation end before the hire date are refused: `IJobRecordRules` refuses a line manager who reports to the employee anywhere down the chain (`EmployeeRulesTests`: ManagerAbove under Manager or Staff, Manager under Staff: 400 "The line manager cannot be one of the employee's reports."); a new employee has no reports, so any manager in service passes, and an unknown manager answers "Choose a line manager in service, other than the employee."; a probation end on the hire date answers 400 "The probation must end after the hire date.".
- [x] A retried save creates one employee and one checklist: the same `requestId` again returns the same employee (200) and adds no row; six saves at once with one key all answer 200 with one employee and one account. The checklist does not exist yet: P3-A11 creates it in the same save, so this key covers it too (note below).
- [x] A draft is not counted in the directory or the dashboard: a draft adds no employee row and leaves the company employee counts unchanged (`Org/GetCompanies`); the directory and the dashboard read employees only (P3-A3, P7).
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the 12 `NU1903` AutoMapper warnings only); migration `P3A2_CreateEmployee` (tables `EmployeeContracts` and `EmployeeDrafts`, `Employees.CreationRequestId` with a filtered unique index); `has-pending-model-changes`: none.
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: a new `Employees` section with 9 endpoints (`GetCreateOptions`, `GetAccountPicker`, `GetManagerPicker`, `CheckPerson`, `CreateEmployee`, `GetDrafts`, `GetDraft`, `SaveDraft`, `DeleteDraft`), the three `Hiring.*` settings, and `employeeCode` in `UserVM`; 26 new keys in both files (275 each); no new permission.

**Tests:** `DoneHR/Tests` 40 of 40 (4 new: the manager loop three ways and a new employee's manager). Runtime checks on the API: 77 of 77 over two starts on a throwaway database (removed after): the options and the role grant flag; both pickers (Arabic spelling, code, company filter, inactive accounts, 403, 400); a new account (code, probation from the Egyptian branch, grade from the position, the `Employee` role only, the file link, login with the work email, the employee code on the users screen); a Saudi branch (probation from `Hiring.ProbationDays` of Saudi Arabia, cost center from the department, manager, suggested role offered); an `Active` start without a probation end; retries and six saves at once; linking an account (names from it, `Employee` role added, its old session refused with 401); scenario 1 and the email cases; an inactive account, a taken user name, and a refused save leaving no employee and no account; the required fields of the setting (line manager or reason, employment type, phone, cost center, first contract); the choices of another company or department and a value of another list; the headcount with `Warn` (saved with the warning) and `Block` (409, nothing made); granting the suggested role (403 without `HrUsers.Manage`, granted by the admin, 400 when the position suggests none); the contract rules, the first contract with its PDF in `Employees/{id}/Contracts`, the signed URL for `HrContract.List` only, a refused file leaving nothing; drafts (save, read, save again, name from the linked account, shape rules, 404, created from a draft removes it, `HrEmployee.Delete` to delete, switched off 409, 403); the company counts; the phase switch; the migration and the new settings after a restart. P3-A1 56 of 56, P2-A4 91 of 91, P2-A3 87 of 87, P2-A2 97 of 97, P2-A1 87 of 87, phase 1 smoke 12 of 12 (now 13 general rows and 31 settings). The API log has no error.

**Decisions:**
- **The first contract is saved now** (user's choice over keeping it on the draft only): `EmployeeContracts` with the type, start (the hire date), end, notice days, weekly hours, and file. P3-A8 adds the status, versions, renewal, the list, and the expiry alert.
- **A new account needs a user name and a first password** (user's choice), as on the users screen; it is made by `IUsersService.AddUserAsync`, so the same rules and messages apply. The employee logs in with the user name or the work email.
- **One person, one file:** a linked account with a file, and a new account whose email belongs to an account, are refused with what exists, so HR opens the file or links the account instead.
- **The save is one transaction under the structure lock** (`OrgStructureLock`), so the chosen records stay active, two saves cannot take a position's last place, and the retry key (`CreationRequestId`) is checked inside the lock. `UnitOfWork.InTransactionAsync` now joins a transaction already open instead of committing it.
- **Settings:** `Hiring.RequiredFields` (the fields HR can make required; line manager and employment type to start, as the prototype marks them), `Hiring.AllowDrafts` (on), `Hiring.ProbationDays` (country setting, 90 days in both countries). Without a line manager, `noManagerReason` is kept as the reason of the hire record.
- **Suggested role:** shown, and given only when ticked by a holder of `HrUsers.Manage` (a System Admin for the System Admin role). A linked account that gets a role has its sessions ended, as on the users screen.
- **Drafts** are a table of their own holding the form as JSON (without the password and the file), so a draft is never counted as an employee. `GetDrafts`, `GetDraft`, and `DeleteDraft` were added to resume and remove them.
- **`GetManagerPicker`** was added for the line manager typed search, since the directory comes with P3-A3. `GetCreateOptions` returns the rules of the form; the lists come from the existing `Org` and `Lookups` endpoints.
- **Contract files** open for `HrContract.List` or `HrContract.Manage` with the employee in scope (`ContractFileAccessRule`).

**Notes for the next parts:**
- P3-A4: the file's job card reads the hire record; `noManagerReason` is its `Reason`.
- P3-A5: `IJobRecordRules` already refuses a manager who reports to the employee.
- P3-A8: build on `EmployeeContracts` and `ContractFileAccessRule`; add the status, version, and probation columns with defaults for the contracts saved at creation.
- P3-A11: create the checklist inside `BLL_HiringService.CreateEmployeeAsync`'s transaction; the retry key then makes it once.
- P10-A2: the salary fields of the create form (step 3 of the prototype) come with packages.
- P13-A3: converting a candidate fills this form and calls `CreateEmployee`.
