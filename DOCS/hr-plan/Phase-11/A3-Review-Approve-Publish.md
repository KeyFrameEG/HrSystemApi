# P11-A3: Review, approval, publish and lock, adjustments

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P11-A2 |
| Branch | `feature/hr-p11` |
| Screens | ش40 (مراجعة، اعتماد، نشر) |
| Sources | SRS FR-PAY-03, BR-04; UI/UX section 22 |

Read `00-General-Plan.md` first.

## Goal

Finance approves what payroll prepared, publishing locks the run, and later corrections go to the next run.

## Scope

1. `GET Payroll/GetReview`: a row per employee with each component, the change vs the previous month (amount, percent, reason; no previous month is not a 100% change), and the explanation of each line.
2. `POST Payroll/SubmitForApproval` (preparer), `POST Payroll/Approve` and `POST Payroll/Reject` with reason (`HrPayroll.Approve`, never the preparer), `POST Payroll/Publish` (`HrPayroll.Publish`): confirmation with period, scope, payslips count, net per currency; double submission prevented; partial failure reported exactly.
3. After publishing: no direct change; corrections (late corrections, late approvals) become `PayrollAdjustment` records applied in the next run (BR-04).
4. Notification to finance when a run awaits approval.

## Checks

- [ ] The preparer cannot approve their own run.
- [ ] A published run refuses any change, and a correction appears in the next run.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
