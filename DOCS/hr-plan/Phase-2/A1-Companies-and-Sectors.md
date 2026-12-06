# P2-A1: Company and sectors

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | Phase 1 |
| Branch | `feature/hr-p2` |
| Screens | ش13 (القطاعات) |
| Sources | SRS 5.1, UI/UX section 10 |

Read `00-General-Plan.md` first.

## Goal

The company and its sectors exist, so departments can be built under them.

## Scope

1. **Company:** one per installation (decision 2026-12-06): names in both languages, country (from setup, read only), logo (private file, used in letters and payslips), print header and footer text. Created by the seeder; HR edits it and can never add a second one.
2. **Sector:** names in both languages, code (unique), head employee (set after P3-A1), active.
3. **Endpoints** under `Org`: `GetCompany`, `EditCompany`, `GetSectors`, `AddSector`, `EditSector`, `SetSectorActive` (write: `HrOrg.Manage`; read: token).
4. No hard delete; deactivation shows the number of departments and employees linked (impact) first.

## Checks

- [ ] No endpoint creates a second company.
- [ ] Sector codes are unique; names required in both languages if the setting says so.
- [ ] Deactivating a sector with departments shows the impact and keeps the history.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
