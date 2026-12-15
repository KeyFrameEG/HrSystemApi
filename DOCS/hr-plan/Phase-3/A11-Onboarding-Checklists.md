# P3-A11: Onboarding checklists

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P3-A2 |
| Branch | `feature/hr-p3` |
| Screens | ش11 |
| Sources | SRS FR-REC-04; UI/UX section 9 |

Read `00-General-Plan.md` first.

## Goal

A new employee gets a checklist from a template, with an owner and a due date for each item.

## Scope

1. **Template:** items with the responsible party (IT, HR, line manager, a specific user, a role) and days before or after the start date (for example: register the fingerprint on the branch device, P8-A3).
2. **Run:** created once per employee at creation (P3-A2); items with owner, due date, status (not started, in progress, done, waiting proof), proof when the policy requires it, progress percentage.
3. Item owners see and update their own items; `HrOnboarding.Manage` sees all.
4. A field `externalTaskId` stays empty until Phase 15 (Done tasks, P15-A7).
5. **Endpoints:** `GET Onboarding/GetTemplates`, `POST Onboarding/SaveTemplate`, `GET Onboarding/GetChecklist?employeeId=`, `POST Onboarding/UpdateItem`, `POST Onboarding/GetMyItems`.
6. Notification to each owner when an item is assigned.
7. **From P3-A2:** create the checklist inside the transaction of `BLL_HiringService.CreateEmployeeAsync`; its retry key (`requestId`) then makes the checklist once.

## Checks

- [ ] Creating an employee creates exactly one checklist with correct due dates.
- [ ] An item owner can update only their items.
- [ ] Completing all items shows 100%.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
