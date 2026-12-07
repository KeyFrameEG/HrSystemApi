# P11-A5: Bank file and journal export

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P11-A3 |
| Branch | `feature/hr-p11` |
| Screens | ش42 (ملف التحويل، تصدير القيود) |
| Sources | SRS FR-PAY-09, 10; UI/UX section 23 |

Read `00-General-Plan.md` first.

## Goal

Payroll produces the bank file and the accounting journal from a published run.

## Scope

1. `POST Payroll/PreviewBankFile`: beneficiaries count, total, missing bank data; `POST Payroll/GenerateBankFile` (`HrPayroll.Export`) in the format chosen in settings; the file records who created it and when, and creating it does not prove payment.
2. `POST Payroll/ExportJournal`: totals by department or cost center for accounting (an export, not a ledger).
3. **Formats** (decision 2026-12-06): a bank file format is a setting (`BankFileFormat`: columns, order, separator, header and totals rows). We start with the one bank finance chooses, and WPS in a Saudi installation; other banks are added later as new formats.

## Checks

- [ ] File and journal totals equal the run totals per currency.
- [ ] Employees with missing bank data are listed before generating.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
