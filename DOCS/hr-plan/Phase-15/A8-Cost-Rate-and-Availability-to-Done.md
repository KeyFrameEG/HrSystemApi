# P15-A8: Cost rate and availability pushed to Done

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P15-A2 |
| Step | S22: Integration with Done (section 7) |
| Branch | `feature/hr-s22` |
| Screens | ش37 |
| Sources | SRS FR-LV-07, BR-05, FR-PAY-11 |

Read `00-General-Plan.md` first.

## Goal

Done knows each employee's cost rate and availability.

## Scope

1. Push the effective cost rate to Done for project costing (Done side decides where it is used), replacing the old `monthlySalary` meaning; Done must stop returning salary in user lists (SRS 6.2).
2. Push availability (on approved leave, terminated) so Done warns when assigning a task or adding to a project team.

## Checks

- [ ] A rate change in HR reaches Done with its effective date.
- [ ] Assigning a task in Done to an employee on leave shows the warning.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
