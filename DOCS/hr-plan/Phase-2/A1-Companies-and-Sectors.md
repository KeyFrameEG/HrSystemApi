# P2-A1: Companies and sectors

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

Companies and sectors exist, so departments can be built under them.

## Scope

1. **Company:** names in both languages, country, logo (private file, used in letters and payslips), print header and footer text, active. One company is created by the seeder from settings; more can be added if the decision allows (section 11).
2. **Sector:** names in both languages, code (unique per company), company, head employee (set after P3-A1), active.
3. **Endpoints** under `Org`: `GetCompanies`, `AddCompany`, `EditCompany`, `GetSectors`, `AddSector`, `EditSector`, `SetSectorActive` (write: `HrOrg.Manage`; read: token).
4. No hard delete; deactivation shows the number of departments and employees linked (impact) first.

## Checks

- [ ] Codes are unique per company; names required in both languages if the setting says so.
- [ ] Deactivating a sector with departments shows the impact and keeps the history.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
