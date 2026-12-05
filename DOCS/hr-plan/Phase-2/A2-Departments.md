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
2. **Cost center:** code, name, active (simple list, used by departments, payroll journal, and overtime).
3. **Validation:** a department cannot be its own parent or the child of one of its sub-departments; the parent must be in the same company.
4. **Impact before deactivation:** `GetImpact` returns linked employees, positions, and sub-departments, and a step to handle them; no hard delete of a department with job history.
5. **Endpoints** under `Org`: `GetDepartments` (filters: sector, active, search), `GetDepartmentTree`, `AddDepartment`, `EditDepartment`, `SetDepartmentActive`, `GetDepartmentImpact`, `GetCostCenters`, `SaveCostCenter`.

## Checks

- [ ] A cycle in the tree is refused with its message.
- [ ] The list returns the employee count per department (zero until Phase 3).
- [ ] Deactivation of a used department returns its impact first.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
