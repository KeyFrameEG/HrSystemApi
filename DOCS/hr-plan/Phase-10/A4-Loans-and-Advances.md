# P10-A4: Loans and advances

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P10-A2, P4-A3 |
| Step | S5: My payslip (section 7) |
| Branch | `feature/hr-s5` |
| Screens | ش38 |
| Sources | SRS FR-PAY-06; UI/UX section 21 |

Read `00-General-Plan.md` first.

## Goal

Loans and advances have schedules and clear statuses, and installments are deducted by payroll.

## Scope

1. **Loan:** employee, amount (system currency), reason, request (P4-A2 loan request), approved amount, disbursement date, deduction start, installments count or value; statuses requested, approved, disbursed, deducting, closed.
2. **Schedule:** each installment with its month and status (scheduled, in run, deducted, not deducted with reason).
3. Approval does not set "disbursed": disbursement is confirmed separately (it can happen outside the system).
4. **Actions** with reason and visible effect: early settlement, waiver, postpone an installment (`HrLoan.Manage`).
5. **Endpoints:** `POST Payroll/GetLoans`, `GET Payroll/GetLoan`, `POST Payroll/ConfirmDisbursement`, `POST Payroll/SettleEarly`, `POST Payroll/PostponeInstallment`.

## Checks

- [ ] An approved loan request creates a loan with its schedule.
- [ ] An installment not deducted for lack of salary is not shown as paid.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
