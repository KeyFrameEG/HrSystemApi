# P6-A2: Handover, clearance, exit interview

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P6-A1, P4-A4 |
| Step | S9: Offboarding (section 7) |
| Branch | `feature/hr-s9` |
| Screens | ش28 (تسليم العمل، الإخلاء، مقابلة المغادرة) |
| Sources | SRS FR-OFF-02, 03, 06; UI/UX section 17 |

Read `00-General-Plan.md` first.

## Goal

Responsibilities are handed over before the last day, clearance items are tracked by their owners, and the exit interview stays confidential.

## Scope

1. **Handover items:** responsibilities held in HR (direct reports as line manager, department or sector head, pending approvals, delegations) with a successor per item and the result per item. Done tasks and projects come in P15-A6.
2. **Clearance:** items per area (IT, HR, manager, finance, assets) from a template, each with owner, due date, status, note, proof when required. Open asset assignments (P3-A10) block clearance completion.
3. **Exit interview** (optional): questions and confidential notes, visible to `HrOffboarding.Manage` only, separate from clearance items.
4. **Endpoints:** `POST Offboarding/GetHandover`, `POST Offboarding/AssignSuccessor`, `POST Offboarding/UpdateClearanceItem`, `POST Offboarding/SaveExitInterview`.

## Checks

- [ ] Clearance cannot be completed while an asset is open.
- [ ] Each handover item shows its result.
- [ ] The exit interview is not visible to the line manager.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
