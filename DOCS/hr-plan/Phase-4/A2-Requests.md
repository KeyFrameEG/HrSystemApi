# P4-A2: Request types and HR requests

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P4-A1 |
| Step | S1: My HR (section 7) |
| Branch | `feature/hr-s1` |
| Screens | ش17, ش18 |
| Sources | SRS FR-ESS-02; UI/UX section 11 |

Read `00-General-Plan.md` first.

## Goal

Employees submit HR requests of configurable types, follow them, and resubmit after a rejection.

## Scope

1. **Request types** (`HrRequestType.Manage`): name, description, visible fields from a fixed set per category, attachment required, linked workflow, active. Categories: salary certificate, experience certificate, data change, loan or advance, business trip, expense claim, resignation.
2. **Fields per category** as in UI/UX section 11 (language and addressee for certificates; data group, current and new value, reason, proof for data change; amount, currency, reason, proposed installments for loans; destination, dates, purpose, project, estimated cost for trips; date, category, amount, currency, receipt, project or cost center for expenses; submission date, proposed last day, reason for resignation).
3. **Submit** for oneself, or on behalf with `HrRequest.SubmitOnBehalf` (the actor and the beneficiary are both shown).
4. **Follow:** `POST Requests/GetMyRequests` (number, type, date, status, current approver, last update; filters type, status, period), `GET Requests/GetRequestById` (summary, path done, current and next, comments, allowed attachments, action log).
5. **After a rejection:** the reason is shown and `POST Requests/Resubmit` creates a new attempt linked to the old one (scenario 5). `POST Requests/Withdraw` while no step has decided, if the setting allows.
6. **Execution:** approval does not mean execution; each category has an execution state (letter issued, data applied, loan created in P10-A4, offboarding case opened in P6-A1).
7. `POST Requests/GetAll` for `HrRequest.ViewAll`.
8. Notifications: submitted (to the current approvers), approved, rejected, returned.

## Checks

- [ ] Scenario 5: a rejected request shows its reason and can be resubmitted.
- [ ] A data change request applies the new values only after approval, and the change is visible in the history.
- [ ] A user cannot open another employee's request outside scope (NotFound).
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
