# P11-A6: End of service and final settlement

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P11-A2, P6-A1 |
| Step | S9: Offboarding (section 7) |
| Branch | `feature/hr-s9` |
| Screens | ش28 (التسوية) |
| Sources | SRS FR-PAY-07, FR-OFF-05; UI/UX section 17 |

Read `00-General-Plan.md` first.

## Goal

The final settlement of a leaving employee is calculated with its sources and replaces the finance referral of P6-A3.

## Scope

1. Settlement lines: remaining salary for the last month, leave encashment from the balance, end-of-service benefit by the payroll rules of the branch's country (P10-A3: service years, termination reason), the decided attendance deductions of the last month (P10-A5), loan recovery, other dues.
2. Visible only to `HrPayroll.View` and `HrOffboarding.Manage` holders with `HrPackage.View`.
3. The settlement is included in the run of its month or paid off-cycle by setting.

## Checks

- [ ] The cases finance wrote give the expected end-of-service amount.
- [ ] The settlement is not visible to the line manager.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
