# P2-A4: Locations (branches)

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P2-A1 |
| Branch | `feature/hr-p2` |
| Screens | ش15 |
| Sources | SRS FR-ORG-04, UI/UX section 10; decisions of 2026-12-07 |

Read `00-General-Plan.md` first.

## Goal

Branches exist with their company, country, time zone, and check-in radius.

## Scope

1. **Location (branch):** company (required, active), country (`EG` or `SA`; it decides the rules of the employees who work there: leave, holidays, weekly off days, payroll, bank file), name, address, time zone (IANA id, suggested from the country), latitude and longitude (manual entry when the map fails), attendance radius in meters, active. No network addresses: check-in uses the phone's GPS only (decision 2026-12-06).
2. A location where employees check in needs coordinates and a radius; a location without them is kept for addresses only and refuses check-in with a clear reason (P8-A2).
3. A branch's company or country cannot change once employees work there (their history keeps its rules); a transfer moves the employees instead (P3-A5).
4. **Endpoints** under `Org`: `GetLocations` (filters: company, country, active), `AddLocation`, `EditLocation`, `SetLocationActive`; a company's active branches count in its impact (P2-A1), so it is not deactivated with them.

## Checks

- [ ] A location without coordinates saves; a radius without coordinates is refused.
- [ ] The time zone must be a valid id.
- [ ] A branch needs an active company and a supported country; its country is refused a change once employees work there.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
