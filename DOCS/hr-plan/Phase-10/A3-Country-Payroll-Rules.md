# P10-A3: Payroll rules (company settings)

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P10-A1 |
| Branch | `feature/hr-p10` |
| Screens | ش26 (الرواتب) |
| Sources | SRS FR-PAY-05, 07; UI/UX section 21 |

Read `00-General-Plan.md` first.

## Goal

Social insurance, tax, end of service, overtime rates, and cut-off are company settings, not code.

## Scope

1. Payroll section in the company settings: social insurance (employee and employer rates, caps, insurable components, by nationality when needed), income tax brackets (or none), end-of-service rule (by service years and termination reason), overtime multipliers, input cut-off day, rounding.
2. Finance (the customer's or ours) gives the rules in writing with calculated examples (decision 2026-12-06); they are entered as settings and the examples become the unit test cases of P11-A2. Seeded from the country template, marked as examples until finance confirms them.
3. Changes are effective-dated and logged.

## Checks

- [ ] Rules are read by effective date in the calculation.
- [ ] Example values are flagged until confirmed.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
