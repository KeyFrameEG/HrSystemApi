# P2-A1: Companies and sectors

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | Phase 1 |
| Branch | `feature/hr-p2` |
| Screens | ش13 (القطاعات، الشركات والفروع), the company choice in the header |
| Sources | SRS 5.1, UI/UX section 10; decisions of 2026-12-07 (plan section 2.10) |

Read `00-General-Plan.md` first.

## Goal

The companies of the installation and their sectors exist, so departments and branches can be built under them.

## Scope

1. **Company:** several per installation (decisions of 2026-12-07): names in both languages, code (unique), headquarters city, logo (private file, used in the letters and payslips of its employees), print header and footer text, active. The company has no country: the country belongs to each branch (P2-A4). The seeder creates the first company once; HR edits it and adds the others.
2. **Sector:** company (required, active), names in both languages, code (unique in the installation), head employee (set after P3-A1), active. A sector's company cannot change once it has departments.
3. **Company filter:** the lists HR uses take an optional `companyId` (here `GetSectors`; each later part adds it to its own lists). It is a filter, never a scope rule (plan section 4.3).
4. **Endpoints** under `Org`: `GetCompanies`, `GetCompany`, `AddCompany`, `EditCompany`, `SetCompanyActive`, `GetCompanyImpact`, `GetSectors`, `AddSector`, `EditSector`, `SetSectorActive` (write: `HrOrg.Manage`; read: token). `Settings/GetCountries` (P1-A10) returns the companies too.
5. No hard delete; deactivation shows its impact first: a company with active sectors (and later cost centers, branches, and employees) is not deactivated; a sector shows the departments and employees linked.

## Checks

- [ ] Several companies can be added; company codes and names are unique (409, also under many requests at once); a company with active sectors refuses deactivation with its impact.
- [ ] Sector codes are unique in the installation and names inside a company; names required in both languages if the setting says so; a sector of an inactive company is refused.
- [ ] `GetSectors` with `companyId` returns that company's sectors only.
- [ ] Deactivating a sector with departments shows the impact and keeps the history.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
