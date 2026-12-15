# P3-A8: Contracts, renewal, versions

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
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

- [ ] Renewal creates version 2 and keeps version 1.
- [ ] An overlapping period is refused.
- [ ] Salary fields are absent for a user without `HrPackage.View`.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
