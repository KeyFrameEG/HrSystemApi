# P3-A4: Employee file tabs

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P3-A2 |
| Branch | `feature/hr-p3` |
| Screens | ش04 |
| Sources | SRS FR-EMP-02, NFR-08; UI/UX section 7; plan section 2.11 |

Read `00-General-Plan.md` first.

## Goal

The employee file shows each tab to the users allowed to see it, and saves each section with its own rules.

## Scope

1. **Header:** name in both languages, code, service status, availability. **Overview:** one card of job facts (company, sector, department, position, grade, employment type, line manager, hire date, branch and country); required actions (missing documents, contract or probation ending, open onboarding or offboarding).
2. **Tabs as sections:** personal, identity documents data, contact, emergency contacts (one primary), dependents, education and experience (end after start), bank (masked, restricted), and the read-only tabs filled by later parts (contracts, documents, assets, attendance and leave, performance).
3. **Edit rules:** HR edits sections with `HrEmployee.Edit`; job data changes only through P3-A5; the employee sees their own file and changes the allowed fields through a data change request (P4-A2), not directly.
4. **Endpoints:** `GET Employees/GetEmployeeById` (sections allowed for the user), `GET Employees/GetSection?section=`, `POST Employees/EditSection`, `GET Employees/ExportMyData` (the employee's own data as JSON, personal data law, SRS NFR-08).
5. Birth date cannot be in the future; identity numbers follow the rules of their document type (country settings of the branch's country, seeded from the country templates); an expired identity document can be saved as history with its status.

## Checks

- [ ] A manager gets the overview and job data only, no identity, bank, or salary.
- [ ] The employee reads their own file and cannot edit job data.
- [ ] Every section edit appears in the audit log.
- [ ] `ExportMyData` returns only the caller's data.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
