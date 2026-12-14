# P3-A2: Create employee

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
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

- [ ] Scenario 1: an existing user with a file is detected and the existing file is returned.
- [ ] The account search finds accounts by part of the name with the Arabic spelling rule (plan section 5.3), marks the ones that have a file, and is refused without `HrEmployee.Add`.
- [ ] A manager loop and a probation end before the hire date are refused.
- [ ] A retried save creates one employee and one checklist.
- [ ] A draft is not counted in the directory or the dashboard.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
