# P2-A1: Companies and sectors

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
| Depends on | Phase 1 |
| Branch | `feature/hr-p2` |
| Screens | ش13 (القطاعات، الشركات والفروع), the company choice in the header, the companies table of ش26 (الشركات والدول) |
| Sources | SRS 5.1, UI/UX section 10; decisions of 2026-12-07 (plan section 2.10) |

Read `00-General-Plan.md` first.

## Goal

The companies of the installation and their sectors exist, so departments and branches can be built under them.

## Scope

1. **Company:** several per installation (decisions of 2026-12-07): names in both languages, code (unique), headquarters city, logo (private file, used in the letters and payslips of its employees), print header and footer text, active. The company has no country: the country belongs to each branch (P2-A4). The seeder creates the first company once; HR edits it and adds the others.
2. **Sector:** company (required, active), names in both languages, code (unique in the installation), head employee (set after P3-A1), active. A sector's company cannot change once it has departments (checked in P2-A2, which adds the departments).
3. **Company filter:** the lists HR uses take an optional `companyId` (here `GetSectors`; each later part adds it to its own lists). It is a filter, never a scope rule (plan section 4.3).
4. **Endpoints** under `Org`: `GetCompanies`, `GetCompany`, `AddCompany`, `EditCompany`, `SetCompanyActive`, `GetCompanyImpact`, `GetSectors`, `AddSector`, `EditSector`, `SetSectorActive` (write: `HrOrg.Manage`; read: token). The companies table of the settings tab "الشركات والدول" reads `GetCompanies`; `Settings/GetCountries` keeps the country settings only.
5. No hard delete; deactivation shows its impact first: a company with active sectors (and later cost centers, branches, and employees) is not deactivated. The impact of deactivating a sector (its departments and employees) is `GetSectorImpact`, built in P2-A2 with the departments it counts.

## Checks

- [x] Several companies can be added; company codes and names are unique (409, also under many requests at once); a company with active sectors refuses deactivation with its impact. `AddCompany` with a PNG logo answers 200 with the id in `outId`; the logo is stored in `Company/{id}` and a user without `HrOrg.Manage` opens it through `Files/SignUrls`. A code taken in another letter case answers 409 "توجد شركة أخرى بنفس الرمز." (Arabic request), a taken English name in another case with spaces 409 "Another company already has this Arabic or English name."; 12 requests at once with one code, then with one name: one 200 and eleven 409 with the right message, never 500. An SVG logo answers 400 `errors.logo` and adds no company. `SetCompanyActive` false with active sectors answers 409 "هذه الشركة لها قطاعات نشطة. انقلها أو أوقفها أولًا." with the `GetCompanyImpact` object in `data` (blocker `Sectors` with the count in its step), and the company stays active; once its sectors are inactive it deactivates (200), leaves the list unless `includeInactive=true`, keeps its code, and its row stays. The last active company answers 409 "لا يمكن إيقاف آخر شركة نشطة.".
- [x] Sector codes are unique in the installation and names inside a company; names required in both languages if the setting says so; a sector of an inactive company is refused. A code taken in another company (other case) answers 409 "يوجد قطاع آخر بنفس الرمز."; the same name in another company is accepted, and in the same company (with spaces) answers 409; moving a sector into a company that has its name answers 409. An unknown or inactive company answers 400 `errors.companyId` "Choose an active company."; activating a sector of an inactive company answers 409 "This sector's company is inactive. Activate the company first."; an inactive sector of an inactive company can still be edited. 12 requests at once with one code, then with one name: one 200 and eleven 409. With `General.RequireNamesInBothLanguages` off, one name is enough (Arabic only, English only, also for a company), the English list shows the Arabic name in its place, and no name answers 400 "أدخل الاسم بالعربي أو الإنجليزي." on both fields; switched back on, editing such a sector needs both names.
- [x] `GetSectors` with `companyId` returns that company's sectors only, with `companyId` and `companyName`; without it, all companies; `companyId=0` answers 400. `GetCompanies` returns each company's active sector count, the names of its active sectors in the request language (sorted; none for a company whose sectors are inactive), and `employeeCount` 0.
- [x] Deactivating a sector with departments shows the impact and keeps the history: deactivation keeps the row and its code, the list leaves it out unless `includeInactive=true`, and the audit log has Created and the Updated rows of each change. The impact count needs the departments table, so `GetSectorImpact` and its check are in P2-A2.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the 12 `NU1903` AutoMapper warnings only); migration `P2A1_CompanyAndSectors` added (`Companies`, `Sectors`), `has-pending-model-changes`: "No changes have been made to the model since the last migration."
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: the 10 `Org` endpoints are in "Organization", the new setting in "Settings", and the 409 row of "Refused requests" says when `data` carries details; 21 new keys in both files (166 each); no new permission (`HrOrg.Manage` exists since P1-A4).

Runtime checks: 87 of 87 over two starts on a throwaway database (removed after), covering the first company from the seeder (once, and HR's edits kept after a restart), the company card and list, the logo (PNG accepted, SVG refused, a replaced logo soft deleted and kept on disk, `removeLogo`, a logo and `removeLogo` together refused), codes and names of companies and sectors, races, moving a sector between companies, impacts and deactivation, 10 rounds of deactivating a company while a sector is added to it (never both accepted, and no active sector is left under an inactive company), the names setting, the phase switch (`Features.Organization` off: 404), 401 and 403, and Arabic messages. A phase 1 smoke on the same database passed 12 of 12 (users, roles, permissions, lookups, notifications, audit, countries, phase flags, the general settings with the new key, 27 settings, and the 409 and 400 bodies of phase 1 unchanged). `DoneHR_Dev` was upgraded by the start ("Applying migration '20261215100050_P2A1_CompanyAndSectors'", "Seeded the first company."). The logs have no error.

**Decisions:**
- **Checked against every screen of the prototype of 2026-12-08** that shows companies or sectors: ش13 (sectors tab, companies and branches tab), the company choice in the header, the companies table of ش26, the company and sector steps of creating an employee, the sector filters (employees, leave calendar, reports, org chart, dashboard), the letterhead, and the payroll run scope. They all read these endpoints; the companies tab lists the names of each company's sectors, so `GetCompanies` returns `sectorNames`. What those screens show from later parts (the number of departments of a sector, the sector head, the branches, the employee counts) comes with P2-A2, P2-A4, and P3-A1.
- **The code from before the decisions of 2026-12-07 was the base:** names, codes, the logo, print texts, the names setting, and the sector rules were kept; the one-company rule (a check constraint and a fixed key) was removed, and the company's country is gone (each branch has one).
- **The first company** is seeded with the code `MAIN` and the names "الشركة" / "Company", only when the table is empty; HR replaces them.
- **The last active company is not deactivated**, so the installation always has a company to work in.
- **Company names are unique** in the installation (each language on its own, empty names excluded), like the codes; **sector names are unique inside their company**, so two companies can each have a "Technology" sector; sector codes stay unique in the installation.
- **An inactive record keeps what it has:** an inactive sector of an inactive company can be edited without choosing another company; a sector is activated only under an active company (409), and a sector is added or moved only to an active company (400 on `companyId`, like the other wrong references).
- **A 409 can carry details:** `ConflictException(messageKey, details)` puts them in `data`. Deactivation uses it to return the impact, so the screen shows what to move without a second call.
- **The structure lock:** adding, editing, activating, and deactivating sectors and companies run in a transaction under `sp_getapplock` `HrOrg.Structure` (`OrgStructureLock`), so a company cannot be deactivated while a sector is added to it.
- **The settings tab "الشركات والدول"** reads its companies table from `Org/GetCompanies` instead of `Settings/GetCountries`, so the companies have one endpoint; P2-A4 adds the branches and their countries to it.
- **The logo is sent with `AddCompany` and `EditCompany` as `multipart/form-data`** (images: PNG, JPEG, WebP), in the file area `Company`, which every signed-in user may open (it is printed on every letter and payslip). On `AddCompany` the company is saved first and the logo after it in one transaction, because the logo's folder is named by the company id.
- **New system setting `General.RequireNamesInBothLanguages`** (yes/no, on to start): on, every organization record needs both names; off, one name is enough and lists show the other name in its place. Lookup values keep both names required (P1-A6).
- **Head employee:** the column `Sectors.HeadEmployeeId` exists without a reference; P3-A1 adds the reference to the employee and the field to the sector endpoints (P3-A1 scope item 7).

**Notes for the next parts:**
- Names of an organization record: call `IOrgNames.CheckAsync(nameAr, nameEn)` (`BLL/Infrastructure/Organization/OrgNames.cs`) and show `nameAr ?? nameEn` (Arabic request) or `nameEn ?? nameAr`; the columns are nullable. Validators reuse `OrgName`, `OrgCode`, and `MaxTrimmed` (`API/Validations/Organization/OrgValidators.cs`); lengths are in `DAL/Config/Organization/OrgLengths`.
- What blocks a deactivation is counted in one place: `IOrgImpact` (`BLL/Infrastructure/Organization/OrgImpact.cs`). P2-A2 adds cost centers to the company's impact and the sector and department impacts; P2-A4 adds branches; Phase 3 adds employees.
- A change that depends on the rest of the structure takes `OrgStructureLock.AcquireAsync(uow)` inside `uow.InTransactionAsync`.
- A unique index with its own name (`CompanyConfig.CodeIndex`, `SectorConfig.CodeIndex`) lets the race 409 say which value was taken (`DbUpdateErrors.IsUniqueViolation(indexName)`).
- `IHrSettings.GetBoolAsync(key)` reads a yes/no system setting.
