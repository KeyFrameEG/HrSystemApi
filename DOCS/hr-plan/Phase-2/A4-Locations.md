# P2-A4: Locations (branches)

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P2-A1 |
| Branch | `feature/hr-p2` |
| Screens | ش15 |
| Sources | SRS FR-ORG-04, UI/UX section 10; decisions of 2026-12-07; prototype of 2026-12-08 (plan section 2.11) |

Read `00-General-Plan.md` first.

## Goal

Branches exist with their company, country, time zone, and check-in radius.

## Scope

1. **Location (branch):** company (required, active), country (`EG` or `SA`; it decides the rules of the employees who work there: leave, holidays, weekly off days, payroll, bank file), name, address, latitude (-90 to 90), longitude (-180 to 180), attendance radius in whole meters (1 or more), time zone (IANA id; the country's when it is not sent), active. All of them are required except the time zone. The coordinates can be typed when the map fails. No network addresses: check-in uses the phone's GPS only (decision 2026-12-06).
2. Every branch has its coordinates and radius, so web check-in always has a point to compare with (P8-A2).
3. The company and the country are chosen when the branch is added and are not editable after that (the history of its employees keeps its rules). A branch added under the wrong company or country is deactivated and added again; a transfer moves employees between branches (P3-A5).
4. **Endpoints** under `Org`: `GetLocations` (filters: company, country, active; each row has the company, the country, and the number of biometric devices, zero until P8-A3, and of employees, zero until Phase 3), `AddLocation`, `EditLocation` (name, address, coordinates, radius, time zone), `SetLocationActive`; a company's active branches count in its impact (P2-A1), so it is not deactivated with them. `GetCompanies` (P2-A1) gains each company's active branches and their countries, for the tab "الشركات والفروع" and the companies table of the settings tab "الشركات والدول".

## Checks

- [ ] A branch without a name, address, latitude, longitude, or radius is refused, and so is a latitude, longitude, or radius out of range.
- [ ] The time zone must be a valid id; a branch added without one gets its country's.
- [ ] A branch needs an active company and a supported country; an edit leaves both unchanged.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
