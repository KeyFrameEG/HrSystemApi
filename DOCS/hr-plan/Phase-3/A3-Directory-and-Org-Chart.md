# P3-A3: Directory and org chart

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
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

- [ ] Each role sees only its scope in the directory and the org chart.
- [ ] Filters combine correctly; empty results return an empty list, not an error.
- [ ] The picker finds a name by part of it in any of the Arabic spellings, returns a limited page, and gives nobody outside the user's scope.
- [ ] An employee whose service ended appears for letters, documents, and leave balances, never for a work purpose, and is the only kind returned for rehire.
- [ ] Vacancies appear only when approved headcount is set.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
