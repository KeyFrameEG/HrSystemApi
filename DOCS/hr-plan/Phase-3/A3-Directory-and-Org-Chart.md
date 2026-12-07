# P3-A3: Directory and org chart

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P3-A1 |
| Branch | `feature/hr-p3` |
| Screens | ش02, ش12 |
| Sources | SRS FR-EMP-07, FR-ORG-05; UI/UX sections 5, 10 |

Read `00-General-Plan.md` first.

## Goal

Users find employees within their scope and see the organization as a tree.

## Scope

1. **Directory** `POST Employees/GetEmployees`: columns code, name (both languages), photo, department, position, manager, employment type, hire date, service status, availability badge. Filters: search by name or code, company, sector, department, position, manager, location, employment type, status. Paging and sorting. Identity, bank, and salary are never list columns.
2. Terminated employees appear only with the status filter and only for HR scope; they are never suggested for new work (BR-05).
3. **Org chart** `POST Employees/GetOrgChart`: the group, then each company (or the chosen one), sector, department, employees, and vacant positions when headcount is enabled; cards hold no sensitive data; also returned as a flat list for mobile and keyboard use.
4. **Pickers** `POST Employees/GetEmployeePicker` (light list for manager, delegate, and assignee pickers, active only, within the scope the picker needs).

## Checks

- [ ] Each role sees only its scope in the directory and the org chart.
- [ ] Filters combine correctly; empty results return an empty list, not an error.
- [ ] Vacancies appear only when approved headcount is set.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
