# P7-A3: Release 1 full test

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P6-A3 |
| Step | S9: Offboarding (section 7) |
| Branch | `feature/hr-s9` |
| Screens | - |
| Sources | UI/UX section 28 (scenarios 1 to 5, 8, 10) |

Read `00-General-Plan.md` first.

## Goal

Release 1 is proven through the API with every role before moving to time and payroll.

## Scope

1. A verification script through the API only: scenarios 1, 2, 3 (without Done tasks), 4, 5, 8, 10 with the seeded personas of the prototype.
2. Scope and field group matrix for every release 1 endpoint and every persona.
3. Scenario 10: a user opens an old notification after their access changed and gets the safe message, no data.
4. `API-Contract.md` complete for phases 1 to 7; deploy checklist for release 1 (phase flags: phases 8 and later off).

## Checks

- [ ] The script passes with 0 failures and cleans up what it creates.
- [ ] Every release 1 endpoint is in `API-Contract.md`.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
