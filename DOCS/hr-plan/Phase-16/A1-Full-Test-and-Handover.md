# P16-A1: Full test of the 10 scenarios and handover

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | Phase 15 |
| Step | S23: Full test and handover (section 7) |
| Branch | `feature/hr-s23` |
| Screens | - |
| Sources | UI/UX sections 28, 30 |

Read `00-General-Plan.md` first.

## Goal

The whole system is proven with every role, and handed over for deployment.

## Scope

1. The 10 scenarios of UI/UX section 28 through the API with the prototype personas, with integration on and off.
2. Scope and field group matrix for every endpoint and persona.
3. `API-Contract.md` complete; permissions matrix complete; deploy checklist (migrations, seed, settings, phase flags, integration settings, Data Protection keys).

## Checks

- [ ] The verification scripts pass with 0 failures.
- [ ] Every endpoint is documented.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
