# P10-A3: Payroll rules per country and monthly exchange rates

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P10-A1 |
| Branch | `feature/hr-p10` |
| Screens | ش26 (الرواتب، الشركات والدول) |
| Sources | SRS FR-PAY-05, 07; UI/UX section 21 |

Read `00-General-Plan.md` first.

## Goal

Social insurance, tax, end of service, overtime rates, and cut-off are country settings, not code, and the law amounts in the local currency use the month's exchange rate.

## Scope

1. Payroll section in the country settings (P1-A10; an employee gets the rules of their branch's country): social insurance (employee and employer rates, caps, insurable components, by nationality when needed), income tax brackets (or none), end-of-service rule (by service years and termination reason), overtime multipliers, input cut-off day, rounding.
2. Finance (the customer's or ours) gives the rules in writing with calculated examples (decision 2026-12-06); they are entered as settings and the examples become the unit test cases of P11-A2. Seeded from the country template, marked as examples until finance confirms them.
3. Changes are effective-dated and logged.
4. **Monthly exchange rate per country** (decisions of 2026-12-07): finance enters, for each payroll month, the rate from the system currency to each country's currency (`ExchangeRate`: country, month, rate, entered by, at). It is used only where the law works in the local currency: social insurance bases and caps, tax brackets, and the bank or WPS file (P11-A5); stored amounts stay in the system currency. When the system currency is the country's currency the rate is 1. A month without its rate blocks calculating that country's employees with a clear exception (P11-A2). A rate used by an approved run cannot change. Endpoints: `POST Payroll/GetExchangeRates`, `POST Payroll/SaveExchangeRate` (`HrPayroll.Prepare` or `HrPayroll.Approve`, logged).

## Checks

- [ ] Rules are read by effective date in the calculation.
- [ ] Example values are flagged until confirmed.
- [ ] Egypt and Saudi Arabia keep separate rules; an employee of the Riyadh branch gets the Saudi rules.
- [ ] A rate used by an approved run refuses a change; a missing rate is reported.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
