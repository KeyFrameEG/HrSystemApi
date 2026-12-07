# P1-A9: Audit log, sensitive-view log, encryption at rest

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
| Depends on | P1-A2 |
| Branch | `feature/hr-p1` |
| Screens | - |
| Sources | SRS SEC-03, SEC-04, NFR-06 |

Read `00-General-Plan.md` first.

## Goal

Every change is audited, every view of sensitive data is logged, and sensitive columns are encrypted in the database.

## Scope

1. **AuditLog:** written from `SaveChanges` for every create, update, and delete of HR entities: entity, id, action, changed fields with old and new values (sensitive values written masked), user, time.
2. **SensitiveViewLog:** a helper the services call when they return a sensitive field group (identity, bank, package, payslip of another employee): user, employee, field group, endpoint, time.
3. **Encryption:** EF value converters on identity numbers, IBAN, and salary amounts, with ASP.NET Data Protection keys stored outside the database (path from configuration). Searching on encrypted columns is not allowed; a masked last-digits column is kept for display where needed.
4. **Endpoints** (`HrAudit.View`): `POST Audit/GetAuditLog` (entity, id, user, period), `POST Audit/GetSensitiveViews` (employee, user, period).

## Checks

- [x] A create, an edit, and a delete appear in the audit log with old and new values: `AddLookup` gives a `Created` entry with the new values, the user id and user name; `EditLookup` an `Updated` entry with only the changed fields (old and new); saving the same values again adds nothing; deactivating gives `IsActive` true to false. A role with its permissions, a removed permission (`Deleted` role claim), a user with a role, a role taken away (`Deleted` user role), and `DeleteRole` (`Deleted` with the old values) are all logged. A new user's password hash is written as `***`, a password change is `PasswordHash` `***` to `***`, and stamps and normalized names are left out; `EditUser` (Identity saves the whole user) records only the two changed fields. A soft delete is a `Deleted` entry. A refused save (409) writes nothing, and twelve same-name adds at once give one entry. A failed and a good login write nothing. The seeder's records are logged without a user on the first start (the 101 lookup values among them), and a restart writes no entry.
- [x] An encrypted column holds no readable value in SQL, and reads back correctly through the API: a temporary encrypted text and amount (removed after the check, with their migration) were stored as protected text with neither value readable in SQL, and read back as `29801011234567` and `15000.50`; the same value is stored differently each time; after a restart the stored keys still read it. The audit log writes encrypted values as `***`, and no plain value is in the audit table or the logs.
- [x] Without `HrAudit.View`: 403 on `GetAuditLog` and `GetSensitiveViews` (standard body, Arabic too); without a token 401. With it, the filters work: entity and id, user, period (today has the entries, 2020 none), paging newest first; `to` before `from`: 400 `errors.to`; page size 0: 400.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the 12 `NU1903` AutoMapper warnings only); migration `P1A9_AuditAndEncryption` added (`AuditLogs`, `SensitiveViewLogs`), `has-pending-model-changes`: no changes.
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: the 2 `Audit` endpoints are documented; no new message (they use the general ones); no new permission (`HrAudit.View` exists since P1-A4 with both names).

Runtime checks: 45 of 45 on a throwaway database over two starts (removed after, with its keys folder), through a temporary endpoint and two temporary encrypted fields with their temporary migration, all removed before the commit. A logged sensitive view appears in `GetSensitiveViews` with the employee, field group, endpoint (`POST /api/...`), user, and time, filtered by employee and by user. A start outside Development without `DataProtection:KeysPath` stops with "'DataProtection:KeysPath' is not configured". The checks of P1-A4 (58), P1-A5 (82), P1-A6 (102), P1-A7 (91) and P1-A8 (51) still pass on this code.

**Fixed inside this part:** removing a permission from a role (`SetRolePermissions`) and taking a role from a user (`SetRoles`) deleted the rows with a bulk delete that skips `SaveChanges`, so those changes would never reach the audit log. They now load and remove the rows, so each removal is a `Deleted` entry.

**Fixed in the Phase 1 checks:** deleting a role (`DeleteRole`) left its permission grants to a database cascade, which the audit log cannot see. The grants are now removed through the context in the same save, so each one is a `Deleted` entry next to the role's.

**How it works:**
- `Context.SaveChanges` collects the changes (`DAL/Audit/AuditTrail.cs`), saves them, then saves their `AuditLog` rows in the same transaction (the caller's, or its own), because an added record gets its key only on the first save. An update is compared with the database values, so a record attached without tracking (Identity's users and roles) logs only what really changed.
- Not logged: the logs themselves, login sessions, notifications and their settings, Identity's tokens and logins (records the system writes for its own work), and the fields `CreatedBy`/`At`, `UpdatedBy`/`At`, stamps, normalized names, and the failed-login count. A bulk update (`ExecuteUpdate`/`ExecuteDelete`) and a database cascade delete skip `SaveChanges`: use them only on records that are not logged, and remove a logged record's children through the context before deleting it.
- `[Encrypted]` on a text or decimal property (`DAL/Security/ColumnEncryption.cs`) stores it with ASP.NET Data Protection; the keys are in `DataProtection:KeysPath` (`App_Data/Keys` in Development, ignored by git). Outside Development the start stops if the path is not set. Back the folder up with the database: without it the encrypted values cannot be read.
- `ISensitiveViewLogger.LogAsync(employeeId, SensitiveFieldGroups.X)` saves at once in its own context; a failure fails the request, so nothing sensitive is shown without its row.

**Notes for the next parts:**
- P3 (employees), P10 (packages), P11 (payslips): mark identity and passport numbers, IBAN, and salary amounts `[Encrypted]`, and add a masked column (last four digits) where a screen shows or searches part of the value. Encrypted columns cannot be filtered or sorted in SQL.
- Call `ISensitiveViewLogger` before returning identity, bank, package, or another employee's payslip data (plan section 4.5), once per employee and group in a response.
- `AuditLog.EntityType` is the class name (`Lookup`, `ApplicationUser`, ``IdentityUserRole`1`` for user roles, ``IdentityRoleClaim`1`` for role permissions); a screen that shows a record's history filters by it and the record id.
