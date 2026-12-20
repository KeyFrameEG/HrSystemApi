# P10-A1: Pay components

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | Phase 3 |
| Step | S5: My payslip (section 7) |
| Branch | `feature/hr-s5` |
| Screens | ش36 |
| Sources | SRS FR-PAY-01; UI/UX section 21 |

Read `00-General-Plan.md` first.

## Goal

Earnings and deductions are defined with their calculation, explained in business words.

## Scope

1. **PayComponent:** name in both languages, earning or deduction, calculation (fixed, percentage of basic, per day, per hour, by schedule), base, multiplier, taxable, insurable, country scope, active, system key for engine components (basic, overtime, absence, loan installment, social insurance, tax).
2. **Example** `POST Payroll/PreviewComponent` computes a sample (for example basic 15,000 / 240 x 3 hours x 1.35).
3. **Endpoints** (`HrPayComponent.Manage`): `GET Payroll/GetComponents`, `POST Payroll/SaveComponent`.
4. No country law or formula is fixed in code before HR and finance approve it (values are settings).

## Checks

- [ ] A system component cannot be deleted; a custom one can be deactivated.
- [ ] The preview gives the expected value for each calculation kind.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
