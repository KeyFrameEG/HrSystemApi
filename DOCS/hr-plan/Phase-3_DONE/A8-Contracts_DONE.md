# P3-A8: Contracts, renewal, versions

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
| Depends on | P3-A4 |
| Branch | `feature/hr-p3` |
| Screens | ش06, ش07 |
| Sources | SRS FR-CON-01, 02, 04; UI/UX section 9 |

Read `00-General-Plan.md` first.

## Goal

Contracts are recorded with versions, renewed from the current one, and alerted before a fixed-term contract ends.

## Scope

1. **Contract:** type (permanent, fixed-term, part-time, contractor), start, end (fixed-term only), probation, notice days, weekly hours, salary package reference (shown only with `HrPackage.View`), file, status (draft, awaiting signature, active, ended).
2. **Versions:** every amendment or renewal creates a new version; the previous one stays readable; periods cannot overlap.
3. **Expiry alert** job for fixed-term contracts (alert days from settings).
4. **Endpoints:** `POST Contracts/GetContracts` (filters employee, department, expiry within 30/60/90, status), `POST Contracts/AddContract`, `POST Contracts/EditContract`, `POST Contracts/RenewContract`, `GET Contracts/GetVersions`.
5. Signature statuses are proposals; no electronic signature (out of scope).
6. **From P3-A2:** the table `EmployeeContracts` exists (type, start, end, notice days, weekly hours, file), and the first contract is saved with the employee; contract files open through `ContractFileAccessRule`. Add the status, version, and probation with defaults for the contracts saved at creation.

## Checks

- [x] Renewal creates version 2 and keeps version 1: renewing the hire's fixed-term contract (ending in 20 days) from day 21 returns version 2 (`Renewal`, same `contractId`, notice 60, pay terms for the holder of `HrPackage.View`); version 1 keeps its status, end date, and notice days in the database; `GetVersions` returns both, version 1 first; the list shows the latest. Renewing version 1 again is 409 naming version 2; a renewal starting before the end is 400; an indefinite contract or one awaiting signature is not renewed (409); an ended fixed term is renewed late. An amendment of a signed contract adds version 2 and leaves version 1 `Active` while it is a draft, then `Ended` once the amendment is signed.
- [x] An overlapping period is refused: a contract of the same employee over the days of a contract awaiting signature is 409 naming it; a draft does not block another contract, but moving that draft on meets the overlap (409); edited within its own days it is saved as it is.
- [x] Salary fields are absent for a user without `HrPackage.View`: the HR manager and the HR specialist get `payTerms: null` in `GetContracts`, `GetVersions`, and every save; sending `payTerms` without the permission is 403 with nothing saved; an amendment by them keeps the pay terms they cannot see; the holder of `HrPackage.View` sees them (each view logged) and may clear them. Pay terms are encrypted at rest and written `***` in the audit log.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the `NU1903` AutoMapper and the `NU1902` Identity warnings only); migration `P3A8_Contracts` (`EmployeeContracts.Status`, `Change`, `Version`, `FirstVersionId`, `PreviousVersionId`, `ProbationDays`, `PayTerms`, `ExpiryAlertedFor`; the contracts saved at creation become `Active`, `Original`, version 1, with the probation days of the hire).
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: `Contracts/GetContracts`, `GetVersions`, `AddContract`, `EditContract`, `RenewContract`, the daily job `Contracts.ExpiryAlerts`, and the notification type `ContractExpiring`; 13 new keys in both files; no new permission (`HrContract.List`, `HrContract.Manage`, and `HrPackage.View` exist).

**Tests:** runtime checks on the API: p3a8 77/77; regression p3a7 54/54, p3a6 67/67, p3a5 77/77, p3a4 94/94, p3a3 69/69, p3a2 77/77, p3a1 56/56, p2a4 91/91, p2a3 87/87, p2a2 97/97, p2a1 87/87, smoke 12/12; xUnit 40/40.

**Decisions:**
- **Versions are rows of one table:** each version is an `EmployeeContract` row; `FirstVersionId` groups a contract and `PreviousVersionId` links each version to the one before (unique, so a version has one next version). Only the latest version changes. A draft or one awaiting signature is edited as it is (it binds nobody yet); a signed version is never changed: `EditContract` adds an amendment, `RenewContract` a renewal. The endpoint list keeps the part's five endpoints; the plan's `GetExpiring` is the `expiresWithinDays` filter of `GetContracts`.
- **Status:** `Draft`, `AwaitingSignature`, `Active` are recorded by HR (no electronic signature). `Ended` is stored when a signed amendment takes over a version, and shown when a signed version's end date has passed (computed on reading, one rule for the list, the filter, and the file). The contract saved with the hire is signed.
- **Periods:** the type and end rule of the hire (fixed term with an end, indefinite without) are shared with `CreateEmployee`. A contract starts on or after the hire date. A renewal starts after the end of the version it renews, and an amendment keeps the rule of the term it amends. Two contracts of an employee may not share a day; a draft does not count, so an abandoned draft never blocks a real contract, and it is checked again when it moves on.
- **Pay terms instead of a package reference:** salary packages are built in P10-A2, so a contract holds its pay terms as text in the salary field group (seen with `HrPackage.View` or `HrPayroll.View` and by the employee, each view logged, encrypted at rest), written only with `HrPackage.View`, as with the grade bands. P10-A2 can link the package.
- **Probation** is kept on the contract in days (`ProbationDays`), like the `Hiring.ProbationDays` setting; the hire fills it from the probation end of the employee, and the migration fills it for the contracts saved before.
- **Who:** `HrContract.List` within the scope; `HrContract.Manage` to add, edit, renew, for an employee in service and never in one's own file (the shared `RefuseChangeAsync` of the scope, now also used by the documents).
- **Alerts:** one daily job at 00:20 UTC for the standing contracts (signed, with no signed amendment or renewal after them) of employees in service, once per end date (`ExpiryAlertedFor`), to the active holders of `HrContract.Manage` who see the employee; a renewal in draft does not stop the alert. The recipients' rule is shared with the documents job (`ScopedHolders`). The file's `ContractEnding` action follows the same standing contract.

**Notes for the next parts:**
- Offboarding (P6-A1) ends the employee's standing contract (its end date) when the service ends; until then a contract of a terminated employee keeps its dates, and no change is allowed (409).
- P10-A2 can replace or link `PayTerms` with the salary package of the contract's period.
