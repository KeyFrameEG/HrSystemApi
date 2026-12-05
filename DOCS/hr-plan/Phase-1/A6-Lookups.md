# P1-A6: Lookups with system keys

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P1-A2 |
| Branch | `feature/hr-p1` |
| Screens | ش26 (القوائم المرجعية) |
| Sources | SRS 6.3 |

Read `00-General-Plan.md` first.

## Goal

Every reference list the HR screens need exists with system keys, and the configurable ones are managed from settings.

## Scope

1. **Entities** `LookupCategory` and `Lookup` (names in both languages, `SystemKey`, `IsSystem`, `IsActive`, order).
2. **Seeded categories:** `Nationality`, `Gender`, `MaritalStatus`, `Religion`, `Bank`, `DocumentType`, `EducationLevel`, `Relationship`, `AssetType`, `TerminationReason`, `ContractType`, `EmploymentType`, `HrRequestCategory`, with system values such as `DocumentType.Passport`.
3. **Endpoints:** `GET Lookups/GetLookups?category=` (token), `POST Lookups/AddLookup`, `POST Lookups/EditLookup`, `POST Lookups/SetActive` (`HrSettings.Manage`). A system value cannot be deactivated or renamed in its key.
4. Code reads lookups by `SystemKey` only.

## Checks

- [ ] All categories and system values are seeded once.
- [ ] A custom value can be added and deactivated; a system value cannot be deactivated.
- [ ] The read endpoint returns names in the request language.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
