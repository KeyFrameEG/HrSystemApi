# P2-A2: Departments and cost centers

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P2-A1 |
| Branch | `feature/hr-p2` |
| Screens | ش13 (الإدارات) |
| Sources | SRS FR-ORG-01, UI/UX section 10 |

Read `00-General-Plan.md` first.

## Goal

Departments form a tree under sectors, each with a head and a cost center.

## Scope

1. **Department:** names in both languages, code (unique), sector, parent department, head employee (after P3-A1), cost center, active.
2. **Cost center:** company (required, active), code, name, active (simple list, used by departments, payroll journal, and overtime). A department may use only a cost center of its sector's company (decisions of 2026-12-07); `GetCostCenters` takes `companyId`.
3. **Validation:** a department cannot be its own parent or the child of one of its sub-departments; the parent must be in the same company.
4. **Impact before deactivation:** `GetDepartmentImpact` returns linked employees, positions, and sub-departments, and a step to handle them; no hard delete of a department with job history. `GetSectorImpact` (from P2-A1, which had no departments to count) returns the sector's departments (all and active) and employees (zero until Phase 3). A company's active cost centers count in `GetCompanyImpact` (blocker in `IOrgImpact`, P2-A1). A sector's company cannot change once it has departments (from P2-A1).
5. **Endpoints** under `Org`: `GetDepartments` (filters: company, sector, active, search), `GetDepartmentTree`, `AddDepartment`, `EditDepartment`, `SetDepartmentActive`, `GetDepartmentImpact`, `GetSectorImpact`, `GetCostCenters`, `SaveCostCenter`. Names follow `General.RequireNamesInBothLanguages` through `IOrgNames` (P2-A1); a department is added only under an active sector.
6. **Kept from the first version of this part** (built before the decisions of 2026-12-07, branch `backup/hr-p2-before-1207`, commit `b8f7f20`; its code is the base of this part): department names are unique among siblings (same sector and parent) and the code everywhere; a sub-department is in its parent's sector, and moving a department to another sector moves its whole branch; an active department always has an active sector, parent, and cost center (chosen only when active, activated only under active ones, and a record with active dependents is not deactivated: 409 with the impact in `data`); wrong references are 400 on their field; every structure change runs under `OrgStructureLock`; the tree is a flat list in tree order with `level` and `parentId`; cost centers have names in both languages, each unique inside the company, and one endpoint `SaveCostCenter` adds (id 0) and edits; impacts are read with a token.

## Checks

- [ ] A cycle in the tree is refused with its message.
- [ ] The list returns the employee count per department (zero until Phase 3).
- [ ] Deactivation of a used department returns its impact first.
- [ ] Deactivating a sector with departments shows the impact (`GetSectorImpact`) and keeps the history (from P2-A1); a sector with departments cannot move to another company.
- [ ] `GetSectors` (P2-A1) returns `departmentCount` (its active departments) and `employeeCount` (zero until Phase 3), for the columns "عدد الإدارات" and "الموظفون" of the sectors tab.
- [ ] A cost center of another company is refused for a department; a company's active cost centers count in its impact (P2-A1).
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
