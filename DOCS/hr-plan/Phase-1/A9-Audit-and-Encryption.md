# P1-A9: Audit log, sensitive-view log, encryption at rest

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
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

- [ ] A create, an edit, and a delete appear in the audit log with old and new values.
- [ ] An encrypted column holds no readable value in SQL, and reads back correctly through the API.
- [ ] Without `HrAudit.View`: 403.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
