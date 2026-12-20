# P9-A2: Timesheet submit, approvals, variance, tolerance

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P9-A1 |
| Step | S12: Timesheets (section 7) |
| Branch | `feature/hr-s12` |
| Screens | ش35 (مراجعة المشروع، سجل القرار) |
| Sources | SRS FR-ATT-07, 08, BR-08; UI/UX section 20; scenario 6 |

Read `00-General-Plan.md` first.

## Goal

Timesheets are submitted and approved, project managers approve only their lines, and the gap with attendance is clear.

## Scope

1. `POST Timesheets/Submit`, `POST Timesheets/Approve` and `POST Timesheets/Return` (line manager, reason for return), `POST Timesheets/ApproveProjectLines` (project manager, own project lines only, when project approval is enabled by setting).
2. A project manager sees only their project's lines, never other projects or salary (scenario 6). A partial project approval is not a full approval.
3. **Variance** `GET Timesheets/GetVariance`: attendance hours vs task hours per day, with the tolerance from settings; over tolerance blocks or warns by setting; the manager override needs a reason (BR-08). The variance is never a pay deduction.
4. **Decision log:** submitted, approved, returned, with reason and date.
5. Reopening an approved timesheet or one in a locked period needs `HrTimesheet.Approve` and a reason (decision pending).

## Checks

- [ ] Scenario 6: 32 hours on two projects, 40 attendance hours: each project manager sees their lines only, the variance is 8 hours.
- [ ] Over-tolerance hours need the override reason.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
