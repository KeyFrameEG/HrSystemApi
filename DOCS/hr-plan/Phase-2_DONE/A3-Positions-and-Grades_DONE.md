# P2-A3: Positions and grades

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
| Depends on | P2-A2 |
| Branch | `feature/hr-p2` |
| Screens | ش14 |
| Sources | SRS FR-ORG-02, FR-ORG-03, UI/UX section 10 |

Read `00-General-Plan.md` first.

## Goal

Positions with headcount budgets and grades with salary bands exist.

## Scope

1. **Grade:** code, name, minimum, midpoint, maximum, in the system currency (P1-A10); once a band exists, `General.Currency` refuses a change, so no amount ever changes its meaning. Bands must rise (min <= mid <= max). The bands are returned only with `HrPackage.View` (restricted data, UI/UX section 10).
2. **Position:** titles in both languages, department, grade, suggested role (a role id, which never gives financial access by itself), approved headcount, active.
3. **Headcount:** the list returns approved, current (filled), and vacant counts (current is zero until Phase 3). Going over the approved number is a warning or a block by setting (`Org.HeadcountOverflow`).
4. **Endpoints** under `Org`: `GetPositions`, `AddPosition`, `EditPosition`, `SetPositionActive`, `GetGrades`, `SaveGrade`.
5. **Department impact:** count the department's active positions in `IOrgImpact.DepartmentAsync` (`positions` and its `Positions` blocker, P2-A2), so a department with active positions is not deactivated. A position is added or moved only under an active department, under the structure lock (`OrgStructureLock`), like departments under sectors. `GetPositions` takes the optional `companyId` filter (the department's company).

## Checks

- [x] Bands out of order are refused: midpoint below minimum answers 400 `errors.midSalary` "The midpoint cannot be less than the minimum.", maximum below midpoint 400 `errors.maxSalary` "The maximum cannot be less than the midpoint." (Arabic "لا يمكن أن يكون الحد الأقصى أقل من الوسط."); a negative amount or three decimals is 400 on its field; equal amounts are accepted.
- [x] A user without `HrPackage.View` gets grades without bands: an HR manager and a plain employee get every grade with `minSalary`, `midSalary`, `maxSalary` `null` and `currency` `USD`; the payroll officer and the admin get the amounts. `SaveGrade` answers 403 to the HR manager (no `HrPackage.View`), the payroll officer (no `HrOrg.Manage`), and a plain employee, and no grade is added.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the 12 `NU1903` AutoMapper warnings only); migration `P2A3_PositionsAndGrades` added (`Grades`, `Positions`), `has-pending-model-changes`: "No changes have been made to the model since the last migration."
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: the 6 endpoints are in "Organization" with the position and grade objects, the tree's `vacantCount`, the impact's `positions`, the new `SaveSettings` and `DeleteRole` errors, and the setting `Org.HeadcountOverflow`; 24 new keys in both files (220 each); no new permission (`HrOrg.Manage` and `HrPackage.View` exist since P1-A4).

Runtime checks: 82 of 82 over two starts on a throwaway database (removed after), covering grades (add and edit, codes in other case, names, bands, the code order, names in the request language, deactivation while an active position uses the grade), the currency lock (a change refused by `SaveSettings` and `PreviewChanges` once a grade exists; the currency sent unchanged with another setting is accepted; a currency change scheduled for tomorrow refuses the first grade, and taking it back allows it), the `Org.HeadcountOverflow` setting (seeded `Warn`, options `Warn` and `Block`, an unknown value refused), positions (add and edit, titles per department, the same title in another department, inactive department, unknown grade and role each on its field at once, headcount limits, the list fields and order, the company, department, active, and search filters, moving to another company's department, an inactive position keeping its inactive department), the department impact and its 409, the tree's `vacantCount`, activation rules for the department and grade, a role suggested by a position not deleted, 12 adds of one title at once (one 200 and eleven 409), 401, 403, the phase switch, and Arabic messages. The P2-A2 checks still pass, 97 of 97, the P2-A1 checks 87 of 87, and the phase 1 smoke checks 12 of 12 (with the new setting counted). The API log has no error.

**Prototype check:** ش14 tab "الوظائف" shows المسمى, بالإنجليزية, الإدارة, الدرجة, الدور المقترح, المعتمد, الحالي, and a badge (تجاوز, N شاغر, مكتمل): all come from `GetPositions` (`nameAr`, `nameEn`, `departmentName`, `gradeCode`, `suggestedRoleName`, `approvedHeadcount`, `currentHeadcount`, `vacantCount`). Tab "الدرجات" for the system admin shows الدرجة, الاسم, الأدنى, الوسط, الأقصى, العملة, and for the HR manager الدرجة, الاسم, and "بيانات مقيدة" in "نطاق الأجر": `GetGrades` with and without the amounts. The org chart (ش12) shows "N شاغر" on a department: `vacantCount` in the `GetDepartmentTree` nodes. The department deactivation warning (ش13) counts its positions: `positions` in `GetDepartmentImpact`. The hire form (Phase 3) lists the department's positions and takes the grade and the suggested role from the chosen one: `GetPositions?departmentId=` with `gradeCode` and `suggestedRoleName`; the requisitions (Phase 13) read the approved and current headcount from the same list.

**Decisions:**
- **Positions and grades have names in both languages** like the other organization records, through `IOrgNames`; a position's titles are unique inside its department, a grade's code and names in the installation. Positions have no code: the prototype shows none.
- **Grades are added and edited by one endpoint, `SaveGrade`, with `isActive`**, like cost centers; a grade an active position uses is not deactivated (409), and a position is given only an active grade and activated only while its grade and department are active.
- **Writing a grade needs `HrPackage.View` besides `HrOrg.Manage`**: nobody sets amounts they are not allowed to see. The controller checks it through `AccessRules` (one policy per endpoint), and the HR manager role, which has `HrOrg.Manage` but not `HrPackage.View`, reads grades without bands and cannot save them, as the prototype shows no grade buttons for that role.
- **Grades are sorted by code**, not by band, so the order tells a user without `HrPackage.View` nothing about the amounts.
- **The currency lock** is in `BLL_SettingsService`: a change of `General.Currency` is refused (409) once any grade exists. A currency change already scheduled for a later day refuses the first grades until it takes effect, unless the last value saved for that day is today's currency.
- **`Org.HeadcountOverflow`** is a system setting in the `general` section (`Warn` to start, or `Block`). Current headcount is zero until Phase 3, so the setting is read there, when an employee fills a position.
- **The suggested role is a reference to the role**, and a role that a position suggests is not deleted (409 on `DeleteRole`), as for a role with users, so the audit log sees every change.
- **A position moves to any active department, also of another company**, while it has no holders.
- **`GetRoleOptions`** (added 2026-12-15, while writing the frontend guide) lists the roles (`id`, `name`) for the suggested role dropdown with `HrOrg.Manage`, because `Roles/GetRoles` needs `HrRoles.Manage`, which the HR manager does not have. Checked by 5 more checks in the P2-A3 script (87 of 87): the HR manager gets every role, system roles first, names in the request language; 403 for a plain user and the payroll officer; 401 without a token; 404 when phase 2 is off.

**Notes for the next parts:**
- P3-A1: count holders (`currentHeadcount`) from the job records in force and make `vacantCount` approved minus holders, never below zero, in `GetPositions` and in the tree (`VacantCount` in `BLL_DepartmentsService.GetDepartmentTreeAsync` sums the approved headcount today). A job record takes only an active position, and its grade is suggested from the position. Filling a position beyond its approved headcount follows `Org.HeadcountOverflow`: `Warn` saves and returns a warning, `Block` refuses (409); lowering `approvedHeadcount` below the holders follows the same setting. A position with holders is not deactivated (blocker with the holders) and does not move to another company's department.
- P3 account creation offers the position's `SuggestedRoleId`; it is never granted without the user choosing it.
- A job change (promotion) shows the new grade's band as a reference only to users with `HrPackage.View`.
