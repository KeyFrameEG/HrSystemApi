# P4-A3: Approvals inbox, decision, bulk approval

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P4-A2 |
| Step | S2: My requests (section 7) |
| Branch | `feature/hr-s2` |
| Screens | ش23, ش24 |
| Sources | SRS FR-ESS-04; UI/UX section 15; scenario 3 |

Read `00-General-Plan.md` first.

## Goal

Approvers see what waits for them, decide with the information their step needs, and approve in bulk where allowed.

## Scope

1. **Inbox** `POST Approvals/GetInbox`: tabs "needs my decision" and "followed before"; columns number, type, employee and department, date, days or amount by type (hidden when the approver may not see it), overdue state, current step; filters type, team, period, overdue, delegated; counts per type.
2. Only requests whose current step is the user (or delegated to them) appear in "needs my decision".
3. **Decision** `GET Approvals/GetDecision`: request data, allowed attachments, before and after, path, action log; `POST Approvals/Approve`, `POST Approvals/Reject` (reason required), `POST Approvals/Return` (for edit, if enabled).
4. **Stale decisions:** a decision on a request that changed since it was opened is refused with the latest state (concurrency token).
5. **Bulk** `POST Approvals/BulkApprove`: only rows the user may decide, never their own request, only request types that allow bulk (setting, never payroll); result per request with reasons.

## Checks

- [ ] A manager sees only requests at their step, not their whole team's.
- [ ] A reject without a reason is refused.
- [ ] Bulk approval with one invalid row approves the others and reports the failure.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
