# P3-A5: Job changes and history

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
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
3. **Save or send for approval:** `POST JobChanges/Save` (direct, `HrEmployee.JobChange`) or `POST JobChanges/SubmitForApproval` when the job change workflow is active (P4-A1, workflow type `JobChange`). `SubmitForApproval` and the pending requests choice moved to P4-A1 (see Decisions).
4. **Future changes** are stored as scheduled and applied by a daily job on their date; `GET JobChanges/GetScheduled`, `POST JobChanges/Cancel` before the date.
5. **History** `POST Employees/GetHistory`: filter by type and period; each item shows before, after, effective date, who, and reason; old salary only with the permission.
6. Two changes on the same day or a backdated change are refused with a message unless the user confirms the override with a reason (policy review, UI/UX section 8).

## Checks

- [x] A future transfer shows "scheduled" and applies on its date by the job: a transfer to the Riyadh branch dated in 10 days is saved as `Scheduled` (message "takes effect on its date"), the file keeps Cairo, `GetScheduled` and the history list it as scheduled, the preview reports the country change Egypt to Saudi Arabia. With its date brought to today, the daily job `Employees.ApplyScheduledJobChanges` triggered through Hangfire applies it: status `Applied`, the file shows Riyadh, the history shows it by the user who saved it (the record itself written by the system), the record before closed the day before. A scheduled change the job cannot apply (a full position after `Org.HeadcountOverflow` became `Block`) is marked `Failed` with its reason and can be cancelled.
- [ ] Changing the manager asks what happens to pending requests and does what the user chose: moved to P4-A1 with `SubmitForApproval` (requests and their approvers exist from P4); a check line is added there. In this part a manager change is saved with its before and after like any field.
- [x] History shows the full chain and never loses a previous value: `GetHistory` gives Promotion, Transfer, Hire newest first, each step with its before and after (Development to Technology), reason, author, and the date a later step closed it; the same-day promotion keeps its confirmation reason; a change before the latest step is refused (409) and cannot be overridden; the rehire keeps the previous service (its record closed on the termination day) and adds the new one; suspend and resume show the status before and after.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the 12 `NU1903` AutoMapper warnings only); migration `P3A5_JobChanges` (the `JobChanges` table and `EmployeeJobRecords.NoManagerReason`, with the no-manager reasons of earlier records moved out of `Reason`).
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: `JobChanges/Preview`, `Save`, `GetScheduled`, `Cancel`, `Employees/GetHistory`, and the daily job; 14 new keys in both files; no new permission (`HrEmployee.JobChange` exists).

**Tests:** runtime checks on the API: 77 of 77 on a throwaway database (removed after), with two companies, three branches, and eleven employees made through `CreateEmployee`; the daily job is run through the Hangfire dashboard's trigger; the API log has no error. Also covered: 403 without `HrEmployee.JobChange` (the HR specialist, a line manager), a field the type does not change, a promotion to another department's position, a transfer that changes nothing, a report as the new manager, a department of another company, backdated and same-day confirmations, cancel (twice, applied, unknown), suspend twice, resume when not suspended, rehire of an employee in service and before the end of the service, rehire with the account opened again and the country's probation, history filters, scope (the line manager and the employee see it, someone outside 404), and the audit log. The earlier scripts of phases 1 to 3 and the xUnit tests pass on this part.

**Decisions:**
- **A job change is its own record** (`JobChanges`) holding only what it changes; applying it adds a job record and closes the one before. A scheduled change applies on top of whatever is in force on its date, so a change made in between is not lost.
- **The history is only added to:** a change cannot take effect before the employee's latest step or status change; a backdated or same-day change needs a confirmation reason, which is kept (`overrideReason`).
- **The daily job** runs at 00:05 UTC, applies every due change oldest first, catches up missed days, and marks a change it cannot apply `Failed` with the reason instead of stopping the others.
- **Fields by type:** transfer: company, branch, department, position, grade, cost center, employment type, manager; promotion: position of the same department and grade; rehire: as transfer plus its start status; suspend and resume: status only (their job choices are not checked again). A new position brings its grade and a new department its cost center unless chosen.
- **Rehire** opens a new service period: the hire date and probation are the new period's, a deactivated account opens again, and the old records and statuses stay. Only `Resigned` or `Terminated` employees.
- **Resume** returns to the status before the suspension (from the status history).
- **The no-manager reason has its own column** on job records, apart from the change reason; the migration moves the values P3-A2 saved in `Reason`.
- **`SubmitForApproval` and the pending requests choice moved to P4-A1:** the workflow engine and the requests do not exist yet; the P4-A1 part file now holds both, with a check.
- **Headcount** follows `Org.HeadcountOverflow` on the effective date, as when hiring.

**Notes for the next parts:**
- P4-A1: `JobChanges/SubmitForApproval` and the pending requests choice (scope item 9 and the new check of that part); reuse `IJobChangeApplier`.
- P6 (offboarding): end the service with a status history row and close the job record (`EffectiveTo`), so rehire and the history work from it.
- P10-A2: add `PayChange` to `JobChangeVM` and the history (old salary only with the permission).
