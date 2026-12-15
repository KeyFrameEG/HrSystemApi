# P2-A2: Departments and cost centers

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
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

- [x] A cycle in the tree is refused with its message: a department under itself or under its sub-sub-department answers 400 `errors.parentId` "A department cannot be under itself or one of its sub-departments.", and the parent stays as it was. Two edits at once (A under B, B under A), 10 rounds: one 200 and one 400 each time.
- [x] The list returns the employee count per department (zero until Phase 3): `employeeCount` 0 in `GetDepartments` and in the tree nodes.
- [x] Deactivation of a used department returns its impact first: a department with active sub-departments answers 409 "This department has employees, positions, or active sub-departments. Move them first." with the `GetDepartmentImpact` object in `data` (blocker `SubDepartments`, 2, and its step) and stays active; a leaf deactivates (200); the rows stay (6 departments, `IsDeleted` 0), and the audit log has the department's Created and Updated rows.
- [x] Deactivating a sector with departments shows the impact (`GetSectorImpact`) and keeps the history (from P2-A1): `GetSectorImpact` returns 4 departments, 4 active, 0 employees, and the `Departments` blocker; `SetSectorActive` false answers 409 "This sector has active departments. Move or deactivate them first." (Arabic "هذا القطاع فيه إدارات نشطة. انقلها أو أوقفها أولًا.") with the same object in `data`. A sector with departments moved to another company answers 400 `errors.companyId` "This sector has departments, so it stays in its company."; a sector without departments moves (200).
- [x] `GetSectors` (P2-A1) returns `departmentCount` and `employeeCount` (zero until Phase 3), for the columns "عدد الإدارات" and "الموظفون" of the sectors tab: 4, 2, and 0 for the three sectors of the checks, and still 4 after one of them is deactivated, because the prototype counts inactive departments too (قطاع الأعمال shows 2: المبيعات and the inactive التسويق).
- [x] A cost center of another company is refused for a department; a company's active cost centers count in its impact (P2-A1): 400 `errors.costCenterId` "Choose a cost center of the sector's company." (Arabic "اختر مركز تكلفة من شركة القطاع."); `GetCompanyImpact` returns `costCenters` 2, `activeCostCenters` 2, and the `CostCenters` blocker, and `SetCompanyActive` false answers 409 with it until the cost centers are deactivated, then 200.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the 12 `NU1903` AutoMapper warnings only); migration `P2A2_Departments` added (`Departments`, `CostCenters`), `has-pending-model-changes`: "No changes have been made to the model since the last migration."
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: the 9 new endpoints are in "Organization", with the new sector fields, the cost center counts of the company impact, and the new errors of `EditSector` and `SetSectorActive`; 30 new keys in both files (196 each), and two P2-A1 messages now name cost centers (`CompanyInUse`, `ImpactStepSectors`); no new permission (`HrOrg.Manage` exists since P1-A4).

Runtime checks: 96 of 96 over two starts on a throwaway database (removed after), covering cost centers (company required and active, a code taken in any company and case, names per company, moving an unused one to another company, the company and active filters, the order), adding and editing departments (unknown, inactive, or wrong sector, parent, and cost center, each on its field at once; codes and sibling names in other case and with spaces; the same name in another sector), cycles, moving a branch inside the company and the refusal to move it to another company, the lists, filters and search (a `_` matches literally), the tree order and the company filter, the impacts and deactivations, the cost center rules with departments (in use, stays in its company, inactive cost center on activation, an inactive department keeps it), the company impact, the names setting, races (12 at once on one code or one sibling name: one 200 and eleven 409; 10 rounds of deactivating a parent while a child is added: never both accepted, and no active department under an inactive parent), 401, 403, the phase switch, and Arabic messages. The P2-A1 checks still pass, 87 of 87 (with the new `CompanyInUse` text), and the phase 1 smoke checks 12 of 12. The API log has no error.

**Decisions:**
- **A department stays in its company.** It moves only to another sector of the same company (400 `errors.sectorId` otherwise), because its cost center, and later its employees and positions, are of that company. For the same reason a sector with departments, active or not, stays in its company (400 `errors.companyId` on `EditSector`), and a cost center that departments use stays in its company (400 `errors.companyId` on `SaveCostCenter`).
- **Cost center codes are unique in the installation**, like company, sector, and department codes; cost center names are unique inside the company, like sector names.
- **A cost center is chosen only under an active company and activated only while its company is active** (409 otherwise), so an active department never points to a cost center of an inactive company; a company with active cost centers is not deactivated (blocker `CostCenters`).
- **The lists and the tree carry the company** (`companyId`, `companyName`) and take the optional `companyId` filter, because the departments tab shows the company under the sector and follows the header company choice. The lists are sorted by company, then sector, then name.
- **`departmentCount` of a sector counts all its departments**, inactive included, as the prototype's sectors tab does; the plan said active ones, and the prototype decides.
- **Wrong references are all reported at once**, each on its field, so the form shows every error in one round.

**Notes for the next parts:**
- What blocks a deactivation is counted in `IOrgImpact` (`BLL/Infrastructure/Organization/OrgImpact.cs`). P2-A3 adds the department's active positions (`positions`, blocker `Positions`); Phase 3 adds employees (`employees` of departments, sectors, and companies, blocker `Employees`).
- `employeeCount` is zero in `GetDepartments`, the tree nodes, `GetSectors`, and `GetCompanies` until P3-A1 counts it.
- The department head (`HeadEmployeeId`, no foreign key yet) is shown in the prototype's table and form; P3-A1 links it to the employee and adds it to the department endpoints, as for the sector head.
- A change that depends on the rest of the structure takes `OrgStructureLock.AcquireAsync(uow)` inside `uow.InTransactionAsync`.
- `OrgNames.IsArabicRequest()` gives the list language for `name` (the other name when that one is empty).
