# P1-A2: Core infrastructure

| Item | Value |
|---|---|
| Status | Done |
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

- [x] `dotnet build DoneHR/API/API.csproj`: 0 errors.
- [x] `dotnet ef database update` creates the database on an empty local server: `DoneHR_Dev` did not exist; after the update `__EFMigrationsHistory` holds `20261206131706_P1A2_Initial` (10.0.15).
- [x] `GET api/Health` answers 200 with the envelope: `{"isDone":true,"message":"الخدمة تعمل.",...}` and with `en-US` "The service is running.".
- [x] A forced exception returns the envelope with the general message, in Arabic and in English by `Accept-Language`: HTTP 500, `statusCode` 1, "حدث خطأ غير متوقع، حاول مرة أخرى لاحقاً." / "An unexpected error occurred. Please try again later."; the exception text appeared in the log only. Also checked: 404 (`statusCode` 2) and 400 with `errors` per field from a FluentValidation validator and from a body that cannot be read, in both languages (temporary local endpoint, not committed).
- [x] No connection string or secret in any committed file: the connection string `ConnectionStrings:HrDb` is in user secrets; a search of the changed files for server, password, and database names found nothing.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: `GET api/Health` and the refused-request envelope are documented; 5 messages in both files; no permissions in this part.

- [x] The building blocks work at runtime (temporary entity, view models, and service on a throwaway database, not committed; 33 of 33 checks passed):
  - Model: base column sizes on the root entity, the `IsDeleted` filter, configurations from the assembly, and no tracking by default.
  - Audit: `CreatedBy` and `CreatedAt` on add; `UpdatedBy` and `UpdatedAt` on update; `CreatedBy` and `CreatedAt` cannot be changed by an update.
  - Soft delete: the row is hidden from `IQueryable`, `GetByIdAsync`, and `FindEntityByAsync`, and stays in the table. A derived type shares the filter and the audit.
  - Transactions: rollback undoes a save; a nested begin joins the open transaction; commit and rollback with no transaction do nothing.
  - AutoMapper: `IMapFrom<>` maps both ways, `IHaveCustomMapping` works, and the configuration is valid.
  - Services: an `IScopedService` interface gives one instance per scope; `BLL_*` classes, `IRepository<>`, and `IUnitOfWork` resolve.
  - Also checked: 409 from `ConflictException` and `PagingParameters` from the query (values and defaults), in both languages.
- [x] Model binding errors use our own messages: a wrong type in the body, a nested field, broken JSON, an empty body, and a wrong type in the query all return 400 with localized messages per field, and no framework text or type names.

**Notes for the next parts:**
- Packages: EF Core 10.0.15, FluentValidation 12.2.0, AutoMapper 14.0.0. `nuget.config` at the repo root uses nuget.org only, and `dotnet-tools.json` pins `dotnet-ef` 10.0.15: run `dotnet tool restore`, then `dotnet tool run dotnet-ef migrations add <Name> --project DoneHR/DAL --startup-project DoneHR/API`.
- Local database: since P1-A3 the local connection string (`Server=.`, Windows login, database `DoneHR_Dev`, no password) is in `appsettings.json` like Done, by the user's decision of 2026-12-06; a server sets its own `ConnectionStrings__HrDb`.
- Queries are not tracked by default (set on the context); `IRepository.Update` attaches the entity.
- Services: an interface that inherits `IScopedService` is registered with its class, and every `BLL_*` class is registered on its own.
- Messages come from `SharedResource` by key; throw `NotFoundException`, `ConflictException(key)`, or `InputValidationException(errors)` from a service, and the middleware builds the envelope.
