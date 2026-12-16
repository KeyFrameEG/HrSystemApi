# P3-A4: Employee file tabs

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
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

- [x] A manager gets the overview and job data only, no identity, bank, or salary: the line manager opens the report's file (header and job card: department, sector, manager, branch and country, grade, employment type, hire date) with `sections` empty and no identity or bank action; `Personal`, `Identity`, `Bank`, `Contact` sections 403; no salary field. The HR specialist gets the four personal sections editable and no identity or bank (403 to read and to edit); the HR manager (`HrEmployee.ViewSensitive`) all six; the payroll officer the bank and the personal sections, none editable (`EditSection` 403).
- [x] The employee reads their own file and cannot edit job data: the employee gets all six sections with `canEdit` false and reads them; `EditSection` on their own file 403 (no `HrEmployee.Edit`); an HR user editing their own file or photo 409 "send a data change request"; the job is not a section (P3-A5). Another employee's file and section 404.
- [x] Every section edit appears in the audit log: `AuditLogs` rows for `Employee` (the birth date change), `EmergencyContact`, `EmployeeDependent`, `EmployeeEducation`, `EmployeeExperience`, `EmployeeDocument`, `EmployeeBankAccount`; none holds the IBAN or an identity number. Identity numbers and the IBAN are stored encrypted (a `LIKE` on the column finds nothing); views of the identity and bank sections are in `SensitiveViewLogs`.
- [x] `ExportMyData` returns only the caller's data: the employee gets their file and every section with the numbers and the IBAN whole, and nothing of another employee; the manager gets their own file only (no identity, no bank); a user without a file 404.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the 12 `NU1903` AutoMapper warnings only); migration `P3A4_EmployeeFile` (six tables and three `Employees` columns), applied on a new database at the API start.
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: `GetEmployeeById`, `GetSection`, `EditSection`, `SetPhoto`, `ExportMyData`, `photoFileName` in `GetEmployees`, the two identity settings; 13 new keys in both files; no new permission.

**Tests:** runtime checks on the API: 94 of 94 on a throwaway database (removed after), with an organization of two companies, three branches (Egypt and Saudi Arabia), and eight employees made through `CreateEmployee`; the API log has no error. Also covered: birth date and issue date in the future, expiry before issue, education ending before it starts, two primary emergency contacts, an id of another file, a lookup not in the branch's country, the national id length per country (14 Egypt, 10 Saudi Arabia, `0` letters and digits after changing the setting), masking, an empty number or IBAN keeping the saved one, an expired document kept as history without an action, the IBAN check digits, a bank of another country, the photo (saved, in the directory, opened by the manager and the employee, not by someone outside the scope, a PDF refused), contract and probation ending actions per viewer. The earlier scripts of phases 1 to 3 and the xUnit tests pass on this part.

**Decisions:**
- **Identity documents are rows of `EmployeeDocuments`** (type, encrypted number, issue and expiry dates); P3-A7 extends the same table with files, replacement, and alerts instead of a second table.
- **Identity number rules are country settings** (`Identity.NationalIdLength`: Egypt 14, Saudi Arabia 10; `Identity.ResidencePermitLength`: Egypt 0, Saudi Arabia 10), following the branch's country; `0`, a passport, and a work permit take 5 to 20 English letters or digits.
- **Who reads which section:** personal, contact, dependents, education: the employee and HR (`HrEmployee.List`, `ViewAll`, `Edit`); identity and bank by their field groups (plan section 4.5). A manager by relationship gets the overview and the job card only.
- **Numbers are masked in the file** (the last four characters), whole only in `ExportMyData`; each view of identity or bank is logged.
- **Nobody edits their own file**, the photo included (409, through the data change request of P4-A2), even with `HrEmployee.Edit`.
- **Lists are replaced as sent** (missing rows soft deleted); identity documents are never removed, an old one stays as history and the required action looks at the newest of each type.
- **One bank account per employee**, the IBAN checked with its check digits, saved upper case without spaces; an empty IBAN keeps the saved one.
- **The photo** is set with `SetPhoto` (`HrEmployee.Edit`) and opens for everyone who sees the employee; `GetEmployees` returns it.
- **Required actions are per viewer:** identity and bank to who sees them, the contract to the employee and contract holders, the probation to everyone who opens the file.

**Notes for the next parts:**
- P3-A5: the job card is the record of today (`EmployeeQueries.Current`); the job changes from there.
- P3-A7: extend `EmployeeDocument` (files, replace history, notes, the expiry job) and add the documents tab; the identity status rule is `DocumentStatuses.Of`.
- P3-A8, P3-A10, P5, P6, P9: add their tabs to `FileSections` and their required actions (`RequiredActionsAsync`).
- P4-A2: the data change request applies its fields through the same section rules (`BLL_EmployeeSectionsService`).
