# P11-A5: Bank file and journal export

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P11-A3 |
| Step | S13: Bank transfer and journal (section 7) |
| Branch | `feature/hr-s13` |
| Screens | ش42 (ملف التحويل، تصدير القيود) |
| Sources | SRS FR-PAY-09, 10; UI/UX section 23 |

Read `00-General-Plan.md` first.

## Goal

Payroll produces the bank file and the accounting journal from a published run.

## Scope

1. `POST Payroll/PreviewBankFile` (per country): beneficiaries count (the employees of that country's branches), total in the system currency, missing bank data; `POST Payroll/GenerateBankFile` (`HrPayroll.Export`) in the format chosen in settings; the file records who created it, when, and the currency code; creating it does not prove payment.
2. `POST Payroll/ExportJournal`: totals by company, then cost center or department, for accounting (an export, not a ledger).
3. **Formats** (decision 2026-12-06): a bank file format is a setting (`BankFileFormat`: columns, order, separator, header and totals rows). We start with one format per country: the bank finance chooses for Egypt, and WPS for Saudi Arabia; other banks are added later as new formats. Amounts are in the system currency (plan section 2.11); the riyal amounts of the WPS file are open with finance (plan section 11, point 13).

## Checks

- [ ] A country's file total equals the run total of that country's employees; journal totals equal the run totals.
- [ ] Employees with missing bank data are listed before generating.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
