# P11-A4: Payslips

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P11-A3 |
| Step | S5: My payslip (section 7) |
| Branch | `feature/hr-s5` |
| Screens | ش41 |
| Sources | SRS FR-PAY-08; UI/UX section 23 |

Read `00-General-Plan.md` first.

## Goal

Each employee sees only their own published payslips and downloads them as bilingual PDF.

## Scope

1. `GET Payroll/GetMyPayslips` (published months), `GET Payroll/GetMyPayslip?runId=` (the employee's company, earnings, deductions, the attendance deduction details: date, type, quantity, and decision, net, explanation, adjustments from earlier periods), `GET Payroll/GetPayslipPrint?runId=` (the filled HTML in Arabic and English with the logo and header of the employee's company; the frontend turns it into a PDF in the browser, as in P3-A9).
2. States: "not published yet", "no payslips". A payslip is not proof of bank transfer.
3. Notification "your payslip is published" without any amount.
4. HR and payroll read other payslips only with `HrPayroll.View` (logged).

## Checks

- [ ] An employee requesting another employee's payslip gets NotFound.
- [ ] A run in review never shows in self-service.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
