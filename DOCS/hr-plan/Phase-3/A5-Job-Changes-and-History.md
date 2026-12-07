# P3-A5: Job changes and history

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P3-A4 |
| Branch | `feature/hr-p3` |
| Screens | ش05, ش04 (وظيفة وتاريخ) |
| Sources | SRS FR-EMP-04, 05; UI/UX section 8 |

Read `00-General-Plan.md` first.

## Goal

Every transfer, promotion, rehire, suspension, or resumption is an effective-dated record with a before-and-after review, and the history is never overwritten.

## Scope

1. **Change types:** transfer (company, branch, department, position, manager, cost center; a branch in another country changes the employee's country rules from the effective date, shown in the preview), promotion (position, grade), rehire (new service period, keeps the previous one), suspend and resume (not a termination). Pay change is added in P10-A2.
2. **Preview** `POST JobChanges/Preview`: before and after, effects (pending requests with the current manager: stay or move, a decision the user takes, never automatic; projects never move by a transfer).
3. **Save or send for approval:** `POST JobChanges/Save` (direct, `HrEmployee.JobChange`) or `POST JobChanges/SubmitForApproval` when the job change workflow is active (P4-A1, workflow type `JobChange`).
4. **Future changes** are stored as scheduled and applied by a daily job on their date; `GET JobChanges/GetScheduled`, `POST JobChanges/Cancel` before the date.
5. **History** `POST Employees/GetHistory`: filter by type and period; each item shows before, after, effective date, who, and reason; old salary only with the permission.
6. Two changes on the same day or a backdated change are refused with a message unless the user confirms the override with a reason (policy review, UI/UX section 8).

## Checks

- [ ] A future transfer shows "scheduled" and applies on its date by the job.
- [ ] Changing the manager asks what happens to pending requests and does what the user chose.
- [ ] History shows the full chain and never loses a previous value.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
