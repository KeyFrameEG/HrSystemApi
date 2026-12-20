# P10-A2: Salary packages, pay change, cost rate

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P10-A1 |
| Step | S5: My payslip (section 7) |
| Branch | `feature/hr-s5` |
| Screens | ش37, ش05 (تعديل أجر) |
| Sources | SRS FR-EMP-06, FR-PAY-02, BR-06; UI/UX sections 8, 21 |

Read `00-General-Plan.md` first.

## Goal

Each employee has an effective-dated package and a separate hourly cost rate, each with its own permission.

## Scope

1. **SalaryPackage** (employee, effective from, lines from components with amounts in the system currency, notes); totals with earnings and deductions separate; history kept.
2. **Pay change** added to job changes (P3-A5): current and new package, effective date (mid-month allowed), reason, document; through the job change workflow when active.
3. **CostRate** (employee, rate in the system currency, effective from): separate from the package; `HrCostRate.View` and `HrCostRate.Manage`.
4. Grade band check: a package outside the grade band gives a warning (policy).
5. **From P3-A2:** the create-employee form (screen ش03, step 3) has no salary fields yet; add the starting package there for users with `HrPackage.Manage`, hidden for the others.
6. **Endpoints:** `GET Payroll/GetPackage?employeeId=` and `GetPackageHistory` (`HrPackage.View`, logged), `POST Payroll/SavePackage` (`HrPackage.Manage`), `GET Payroll/GetCostRate`, `POST Payroll/SaveCostRate`.

## Checks

- [ ] A user without `HrPackage.View` gets 403 on packages, and salary fields are absent everywhere else.
- [ ] A mid-month package change keeps both records with their dates.
- [ ] Viewing a package is logged.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
