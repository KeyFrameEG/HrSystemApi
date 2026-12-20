# P15-A7: Onboarding and clearance items as Done tasks

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P15-A2 |
| Step | S22: Integration with Done (section 7) |
| Branch | `feature/hr-s22` |
| Screens | ش11, ش28 |
| Sources | SRS FR-REC-04, FR-OFF-02 |

Read `00-General-Plan.md` first.

## Goal

Onboarding and clearance items become Done tasks for their owners, and their status comes back.

## Scope

1. Creating a checklist creates a Done task per item for the owner (when the owner has a Done account), storing `externalTaskId`; no duplicates on retries.
2. A completed Done task updates the item, except items that need proof by policy.

## Checks

- [ ] Each item creates one Done task, and completion syncs back.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
