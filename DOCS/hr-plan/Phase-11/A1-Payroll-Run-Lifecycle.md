# P11-A1: Payroll run lifecycle

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | Phase 10, P8-A4, P8-A6, P5-A5 |
| Step | S5: My payslip (section 7) |
| Branch | `feature/hr-s5` |
| Screens | ش39, ش40 |
| Sources | SRS FR-PAY-03, NFR-03; UI/UX section 22 |

Read `00-General-Plan.md` first.

## Goal

Payroll runs move through their statuses with the right permission at each step, and never run twice for the same scope and period.

## Scope

1. **PayrollRun:** period, scope (all companies, one company, a sector, or a department), the system currency, inputs cut-off date, status (draft, calculating, review, awaiting approval, approved, published and locked), preparer, approver, times.
2. **Create** `POST Payroll/CreateRun` (`HrPayroll.Prepare`): refused if a run exists for the same scope and period. **Inputs** `GET Payroll/GetRunInputs`: attendance (web and device), attendance deductions (approved, exceptions, and the pending count, P10-A5), unpaid leave, approved overtime (with pending items listed), loan installments, one-off additions and deductions; `POST Payroll/LockInputs`.
3. A lock protects a run from two concurrent calculations (NFR-03).
4. `POST Payroll/GetRuns`: period, scope, currency, employees included, totals (with permission), status, preparer and approver.

## Checks

- [ ] A duplicate run for the same scope and period is refused.
- [ ] Each status change needs its permission.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
