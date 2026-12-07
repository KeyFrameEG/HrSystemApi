# P2-A4: Locations

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P2-A1 |
| Branch | `feature/hr-p2` |
| Screens | ش15 |
| Sources | SRS FR-ORG-04, UI/UX section 10 |

Read `00-General-Plan.md` first.

## Goal

Work locations exist with their time zone and the check-in radius.

## Scope

1. **Location:** name, address, time zone (IANA id), latitude and longitude (manual entry when the map fails), attendance radius in meters, active. No network addresses: check-in uses the phone's GPS only (decision 2026-12-06).
2. A location where employees check in needs coordinates and a radius; a location without them is kept for addresses only and refuses check-in with a clear reason (P8-A2).
3. **Endpoints** under `Org`: `GetLocations`, `AddLocation`, `EditLocation`, `SetLocationActive`.

## Checks

- [ ] A location without coordinates saves; a radius without coordinates is refused.
- [ ] The time zone must be a valid id.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
