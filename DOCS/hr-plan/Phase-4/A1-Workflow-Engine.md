# P4-A1: Workflow engine and workflow setup

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | Phase 3 |
| Step | S1: My HR (section 7) |
| Branch | `feature/hr-s1` |
| Screens | ش25 |
| Sources | SRS FR-ESS-03; UI/UX section 16 |

Read `00-General-Plan.md` first.

## Goal

Any request type runs through configurable approval steps chosen by conditions, with versions.

## Scope

1. **Definition:** name, request type, scope (company, sector, department), conditions (days, amount, department, leave type), ordered steps, escalation hours per step, fallback rule, active, version.
2. **Step kinds:** line manager, department head, sector head, role (a role id: for example HR or finance), specific user. No role names in code.
3. **Instance:** created on submission from the matching definition version; current step, actions (approve, reject with reason, return for edit), history.
4. **Validation before activation:** a step with no approver blocks activation; a request that may reach its submitter skips to the next level; overlapping conditions or two matching workflows are reported and must be ordered, never chosen silently.
5. **Versions:** saving an active workflow creates a new version for new requests; running requests follow the setting (`Workflow.RunningRequests`: keep the old version or move).
6. **Preview** `POST Workflows/Preview` with a sample request shows the path with names.
7. **Endpoints** (`HrWorkflow.Manage`): `GET Workflows/GetWorkflows`, `GET Workflows/GetWorkflow`, `POST Workflows/SaveWorkflow`, `POST Workflows/Activate`, `POST Workflows/Stop`, `POST Workflows/Preview`.
8. Seeded workflows from the prototype (leave up to 3 days, more than 3 days, sick leave, loan, certificate, data change, attendance correction, overtime, resignation, payroll run, job change as draft).
9. **Job change approval** (moved from P3-A5, which saves job changes directly): `POST JobChanges/SubmitForApproval` takes the body of `JobChanges/Save`, checks it the same way (`IJobChangeApplier.PrepareAsync`), and keeps the change pending approval; the final approval applies it, or schedules it when its date is ahead. When the change gives the employee a new line manager, `JobChanges/Preview` returns the number of requests waiting at the old one and the user chooses whether they stay or move; the choice is required when there are any, and is carried out when the change applies.

## Rules

- The engine is generic: later parts (leave, corrections, overtime, timesheets, payroll, requisitions, job changes) only register their request type and condition fields.

## Checks

- [ ] The right workflow is chosen by the conditions; overlapping conditions are reported.
- [ ] A workflow with a missing approver cannot be activated.
- [ ] Editing an active workflow creates a new version and running requests follow the setting.
- [ ] A job change sent for approval applies only after the final approval; changing the manager asks what happens to the pending requests and does what the user chose.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
