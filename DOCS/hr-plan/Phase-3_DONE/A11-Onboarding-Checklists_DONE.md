# P3-A11: Onboarding checklists

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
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

- [x] Creating an employee creates exactly one checklist with correct due dates: an employee created as `Onboarding` gets one checklist whose seven items copy the template with the start date plus each offset (day -2 for the IT item, day 30 for the follow-up), the line manager's items naming the manager's user; a retry with the same request id makes no second checklist and no second notification; an employee saved as `Active` gets none; without a line manager the manager's items go to HR.
- [x] An item owner can update only their items: the line manager updates their item and gets 404 on HR's; a user of the IT role marks its item done (409 without the required proof, then done with who and when); the new employee gets 404; HR with `HrOnboarding.Manage` updates any item in scope (404 outside it, 409 on their own checklist).
- [x] Completing all items shows 100%: `progress` 100 with `doneCount` 7 of 7, and the done items leave the owners' open items.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the `NU1903` AutoMapper and the `NU1902` Identity warnings only); migration `P3A11_Onboarding` (`OnboardingTemplateItems`, `OnboardingChecklists`, `OnboardingItems`).
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: `Onboarding/GetTemplates`, `SaveTemplate`, `GetChecklist`, `UpdateItem`, `GetMyItems`, and `hasOnboardingChecklist` in the `CreateEmployee` summary; 6 new keys in both files (the messages and the notification `OnboardingItemsAssigned`); no new permission (`HrOnboarding.Manage` exists).

**Tests:** runtime checks on the API: p3a11 59/59; regression p3a10 45/45, p3a9 57/57, p3a8 77/77, p3a7 54/54, p3a6 67/67, p3a5 77/77, p3a4 94/94, p3a3 69/69, p3a2 77/77, p3a1 56/56, p2a4 91/91, p2a3 87/87, p2a2 97/97, p2a1 87/87, smoke 12/12; xUnit 40/40.

**Decisions:**
- **One template** for the installation, seeded once with six items (four for HR on day 0, two for the line manager on days 1 and 30) and edited by `HrOnboarding.Manage`; `SaveTemplate` replaces the list in its order. A checklist copies the items, so a later change touches only the employees created after it.
- **Owners:** HR (the holders of `HrOnboarding.Manage` who see the employee), the line manager (resolved to the manager's user when the checklist is made, HR when there is none), one user, or a role. IT is a role the installation creates and names in an item; no IT role is seeded.
- **Which employees:** a checklist is made for the start statuses `Onboarding` and `Probation`, inside the creation's transaction (the retry key keeps it single); `Active` means a file registered for someone already working (an import of existing staff), so no checklist and no notifications. `FollowOnboarding` appears in the next actions only when a checklist was made.
- **Proof:** an item that requires a proof is done only with one (409); `WaitingProof` is a status the owner sets while waiting for it. The proof lives in the new `EmployeeOnboarding` file area and opens for HR in scope and for the item's owner.
- **Who sees what:** an owner sees and updates their own items wherever the employee is (the line manager is not HR); `HrOnboarding.Manage` in scope sees and updates all, never on their own checklist; others get 404. `GetMyItems` gathers one's items across checklists.
- **Notifications:** one per owner per checklist, sent after the save commits, with the count and the first due date (not one per item).
- **`externalTaskId`** is an empty integer column until P15-A7 links the items to Done's tasks.

**Notes for the next parts:**
- P8-A3: the fingerprint item is a plain item until the devices exist; it can be ticked by the device enrolment later.
- P15-A7: fill `externalTaskId` when an item is pushed to Done as a task.
- A rehire (P3-A5) makes no new checklist: the checklist is one per employee.
- P6-A2 (clearance): its items have the same shape (owner, due date, status, note, proof); reuse these tables by adding a kind (onboarding, clearance) and the offboarding case, rather than a second set.
- P13-A3: converting a candidate goes through `CreateEmployeeAsync`, so the checklist comes with it.
