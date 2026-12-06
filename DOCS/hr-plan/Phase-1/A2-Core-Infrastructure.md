# P1-A2: Core infrastructure

| Item | Value |
|---|---|
| Status | In Progress |
| Owner | Mustafa |
| Depends on | P1-A1 |
| Branch | `feature/hr-p1` |
| Screens | - |
| Sources | SRS 6.1 (base entity), 8.2 (conventions) |

Read `00-General-Plan.md` first.

## Goal

The shared building blocks every part uses are in place, and the database is created from the first migration.

## Scope

1. **Packages:** EF Core SQL Server, EF Core Design (tools), AutoMapper, FluentValidation, Hangfire (added in P1-A10), with versions that target .NET 10. Nothing else.
2. **Base entity** in `DAL/Entities/BaseEntity.cs`: `Id`, `CreatedBy`, `CreatedAt`, `UpdatedBy`, `UpdatedAt`, `IsDeleted`, `IsSystem`, `SystemKey`. A query filter on `IsDeleted` for every entity that inherits it.
3. **Context** in `DAL/Context.cs` with `ApplyConfigurationsFromAssembly`, audit fields filled in `SaveChanges` from the current user, and the connection string read from configuration (user secrets locally, never in a committed file).
4. **Unit of work and repository** in the style of Done (`IUnitOfWork`, generic repository), so a pattern copied from Done fits.
5. **Envelope** `Helper/RequestResponse` (`isDone`, `message`, `data`, `outId`, `totalCount`) and the paging model (`pageNumber`, `pageSize`, `sortBy`, `sortType`).
6. **Errors:** one exception middleware that returns the envelope with a general message and logs the detail; validation errors return the envelope with `errors` per field.
7. **Localization:** `Helper/Resources/SharedResource.ar-EG.resx` and `SharedResource.en-US.resx`, request culture from `Accept-Language`, default `ar-EG`.
8. **Mapping and validation:** AutoMapper profiles found by assembly (the `IMapFrom<>` pattern of Done), FluentValidation validators registered from the API assembly.
9. **Health endpoint** `GET api/Health` (no token) that answers 200, to prove the API runs.
10. **First migration** `P1A2_Initial` with no business tables yet (only what this part adds).

## Checks

- [ ] `dotnet build DoneHR/API/API.csproj`: 0 errors.
- [ ] `dotnet ef database update` creates the database on an empty local server.
- [ ] `GET api/Health` answers 200 with the envelope.
- [ ] A forced exception returns the envelope with the general message, in Arabic and in English by `Accept-Language`.
- [ ] No connection string or secret in any committed file.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
