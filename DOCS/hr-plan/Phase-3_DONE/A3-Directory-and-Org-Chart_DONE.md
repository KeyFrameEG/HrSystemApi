# P3-A3: Directory and org chart

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
| Depends on | P3-A1 |
| Branch | `feature/hr-p3` |
| Screens | ش02, ش12 |
| Sources | SRS FR-EMP-07, FR-ORG-05; UI/UX sections 5, 10; plan section 2.11 |

Read `00-General-Plan.md` first.

## Goal

Users find employees within their scope and see the organization as a tree.

## Scope

1. **Directory** `POST Employees/GetEmployees`: columns code, name (both languages), photo, department, position, manager, employment type, hire date, service status, availability badge. Filters: search by name (with the Arabic spelling rule, plan section 5.3) or code, company, sector, department, position, manager, location, employment type, status. Paging and sorting. Identity, bank, and salary are never list columns.
2. Terminated employees appear only with the status filter and only for HR scope; they are never suggested for new work (BR-05).
3. **Org chart** `POST Employees/GetOrgChart`: the group, then each company (or the chosen one), sector, department, employees, and vacant positions when headcount is enabled; cards hold no sensitive data; also returned as a flat list for mobile and keyboard use.
4. **Picker** `POST Employees/GetEmployeePicker`: every field that chooses an employee is a search box, so one endpoint takes the typed text (part of the name or the code, with the Arabic spelling rule), the purpose, and the optional `companyId`, and returns a short page of matches (id, code, name, department, branch and country). Empty text returns the first page. The purpose decides who is returned, and the server checks it with the permission of the screen it serves:
   - Work purposes return employees still in service only (BR-05): manager (without the employee and their reports), department or sector head, job change, assets, leave delegate, approval delegation, task reassignment, handover, named approver, packages, device numbers (the branch of the device).
   - Record purposes return employees whose service ended too, with their status: letters, documents, leave balances.
   - Rehire returns only employees whose service ended.

## Checks

- [x] Each role sees only its scope in the directory and the org chart: `GetEmployees` gives the HR specialist (`HrEmployee.ViewAll`) and the admin every employee in service; the line manager themself and their report; the department head (with a sub-department) their four people; the sector head the whole sector and nobody of another; an employee without reports and a user without a file 403. `GetOrgChart` keeps the whole structure for everyone and lists as people only the user's scope (the line manager two, an employee only themself).
- [x] Filters combine correctly; empty results return an empty list, not an error: company, sector, department (exact), position, manager, branch, employment type, and two combined; inside a manager's scope too; no match gives `[]` with `totalCount` 0 (200); paging (`totalCount` of all), default order by code, sort by English name descending; an unknown status or sort, a page size above 100: 400.
- [x] The picker finds a name by part of it in any of the Arabic spellings, returns a limited page, and gives nobody outside the user's scope: "احمد" finds "أحمد", "مني" finds "منى", "فاطمه" finds "فاطمة", and the code; empty search and a search with 22 matches both give 20; karim given `HrAsset.Manage` finds only his team for `Asset`; the leave delegate gives colleagues of the user's company in service, never the user, nobody of another company; without the purpose's permission 403; an unknown purpose 400.
- [x] An employee whose service ended appears for letters, documents, and leave balances, never for a work purpose, and is the only kind returned for rehire: a terminated employee is found for `Letter`, `Document`, `LeaveBalance` with his status, not for `Asset`, `JobChange`, `Manager`, `Handover`; `Rehire` gives him only. The directory lists him only with `serviceStatus=Terminated`, for HR (a manager gets an empty list).
- [x] Vacancies appear only when approved headcount is set: every position has an approved headcount (required since P2-A3), so a position shows a vacancy only while its holders are below it: the full CEO and Tech Lead positions are not listed, Analyst shows 1 (2 minus 1), Developer 38 (40 minus 2), HR Specialist 2.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the 12 `NU1903` AutoMapper warnings only); no migration.
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: `GetEmployees`, `GetOrgChart`, `GetEmployeePicker` (with the purposes table); no new message (the existing "invalid value" message); no new permission.

**Tests:** runtime checks on the API: 69 of 69 on a throwaway database (removed after), with an organization of two companies and three branches and ten employees made through `CreateEmployee`; the API log has no error.

**Decisions:**
- **Who opens the directory:** HR by permission (`HrEmployee.List`, `HrEmployee.ViewAll`), and a line manager or a head by relationship (the prototype gives the screen to the sector manager and the line manager; plan section 4.3); anyone else 403. The rows always follow the scope.
- **The org chart is for every signed-in user** (the prototype opens it to all roles): the structure, heads, counts, and vacancies are shown as the `Org` screens already show them; the people on the cards are the user's scope only.
- **The record shown for an employee** is their job record of today: the last one when the service ended, the first one when the hire is ahead (`EmployeeQueries.Current`).
- **Ended service:** `Resigned` and `Terminated` appear only when asked for by the status filter and only for HR; for a manager the filter gives an empty list instead of 403.
- **Picker purposes and permissions** are one table (`EmployeePickerPurposes`); each purpose opens with the permission of the screen it serves. The leave delegate, approval delegate, and task reassignment also give colleagues of the user's own company, since an employee sees only themself and must still choose a colleague; they get only the name, code, department, and branch.
- **Vacancies** are listed per position (approved minus holders, when above zero); every position has an approved headcount.
- **The photo** column of the directory comes with the employee file (P3-A4), where the photo is uploaded.

**Notes for the next parts:**
- P3-A4: add the photo and return it in `GetEmployees` rows.
- P3-A5, P3-A7, P3-A9, P3-A10, P5, P6, P8-A3, P10-A2: choose employees with `GetEmployeePicker` and the purpose of the screen.
- P5, P6: fill `availability` in the directory and the org chart (`OnLeave`, `Offboarding`).
