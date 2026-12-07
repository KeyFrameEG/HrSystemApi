# P11-A2: Payroll calculation engine

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P11-A1 |
| Branch | `feature/hr-p11` |
| Screens | ش40 (احتساب) |
| Sources | SRS FR-PAY-03, 04, 05; NFR-01, NFR-11 |

Read `00-General-Plan.md` first.

## Goal

The calculation runs in the background with progress and gives an explained line for every amount.

## Scope

1. `POST Payroll/Calculate` starts a background job; `GET Payroll/GetProgress` returns done, total, errors, last calculation time.
2. **Per employee:** period days, basic and allowances from the package effective on each day (proration for joiners, leavers, and mid-month changes), attendance deductions (P10-A5: approved ones, and pending ones marked provisional; exceptions are not deducted), unpaid leave, approved overtime, loan installments, social insurance and tax by the rules of the branch's country (the branch on the period end; a country change inside the period is an exception), law amounts converted with the month's rate (P10-A3), adjustments from previous runs, net.
3. Each line records its source (package, attendance day, overtime request, loan installment, adjustment).
4. **Exceptions:** missing bank data, unapproved input, a missing exchange rate, a country change inside the period, joiner or leaver, mid-month change, negative net, missing policy data; finance decides by setting which ones block publishing.
5. Unit tests for proration, insurance, overtime, and loan deduction with the cases finance wrote with examples (P10-A3, NFR-11).
6. 1,000 employees calculate in under 60 seconds (NFR-01).

## Checks

- [ ] Scenario 7 inputs give the expected net per employee in the unit tests.
- [ ] Employees of the Cairo and Riyadh branches of one company get their own country's insurance and tax in one run.
- [ ] A rerun after an input change recalculates without duplicating lines.
- [ ] Performance target met with 1,000 seeded employees.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
