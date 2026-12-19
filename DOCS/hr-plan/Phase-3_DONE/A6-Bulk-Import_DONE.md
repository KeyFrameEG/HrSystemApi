# P3-A6: Bulk import and data quality

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
| Depends on | P3-A2 |
| Branch | `feature/hr-p3` |
| Screens | ش02 (الاستيراد وجودة البيانات) |
| Sources | SRS FR-EMP-08; UI/UX section 5 |

Read `00-General-Plan.md` first.

## Goal

HR imports employees from Excel with a preview, validation per row, and an error report.

## Scope

1. **Steps:** upload, map columns, preview rows, validate, commit, error report. Endpoints `POST EmployeeImport/Upload`, `POST EmployeeImport/MapColumns`, `POST EmployeeImport/Validate`, `POST EmployeeImport/Commit`, `GET EmployeeImport/GetErrors` (`HrEmployee.Import`).
2. **Checks per row:** required fields, duplicate or missing codes, unknown companies, branches, departments, or positions, a department or branch of another company, duplicate users or emails, similar employment types (reported for review).
3. Success of some rows never hides the failure of others; commit imports valid rows only, and the result lists each failed row with its reason.
4. File format and batch size: `.xlsx` only (fixed), and the rows of one file are the system setting `Import.MaxRows` (see Decisions).

## Checks

- [x] A file with valid and invalid rows imports the valid ones and reports each invalid one: a file of 24 rows gives 4 `Valid`, 2 `Warning` (no code, an account to link), 1 `NeedsReview` (an employment type written differently), and 17 `Error` rows, each with its field and reason (duplicate email and code in the file with the first row, unknown company, department of another company, branch of another company, position of another department, bad date, bad start status, code of an employee, account with a file, inactive account, manager on a later row or on a refused row, name missing, fixed term without an end, employment type required by the setting, user name twice). The commit imports the 6 rows only, with their codes, the line manager of an earlier row, the `dd/mm/yyyy` hire date, the fixed-term contract, the linked account, and the email's user name; the refused rows stay in the report with their cells. A row refused at the commit (its email used in between) is `Failed` with its reason and leaves nothing behind while the next row is imported.
- [x] Importing the same file twice creates no duplicates: the second upload of the same file refuses every row imported the first time (code or email taken), and its commit adds only the row whose manager now exists; `IMP-001` stays one employee. Committing a batch twice answers 409.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the `NU1903` AutoMapper and the `NU1902` Identity warnings only); migration `P3A6_EmployeeImport` (`ImportBatches`, `ImportRows`).
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: `EmployeeImport/Upload`, `MapColumns`, `Validate`, `Commit`, `GetErrors`, and the setting `Import.MaxRows`; 40 new keys in both files (messages, the 19 field labels, the setting's name); no new permission (`HrEmployee.Import` exists).

**Tests:** runtime checks on the API: 67 of 67 on a throwaway database (removed after), with two companies, three branches, four employees made through `CreateEmployee`, a free account, and an inactive one; the `.xlsx` files are built by the script; the API log has no error. Also covered: 403 without `HrEmployee.Import` (the HR specialist), 401 without a token, no file, a PDF, a cut zip, a package without a workbook, no headers, no rows, more rows than `Import.MaxRows`, the mapping refusals (unknown field, column out of range, a column twice, a required field missing), the order of the steps (409 before mapping and before validating, after the commit), another user's batch and an unknown one (404), the suggested mapping by Arabic label and by key, issues in the validating user's language, a commit run with a refused row and a headcount warning, and the audit log (batches and employees audited, rows not). The earlier scripts of phases 1 to 3 (p3a5 77, p3a4 94, p3a3 69, p3a2 77, p3a1 56, p2a4 91, p2a3 87, p2a2 97, p2a1 87, smoke 12) and the 40 xUnit tests pass on this part.

**Decisions:**
- **Format and size:** `.xlsx` only, the first sheet, headers on row 1; CSV is left out (Arabic text and dates break in it when Excel saves it). The rows of one file are the system setting `Import.MaxRows` (300 to start, 10 to 1000) so the commit finishes within one request; the file size is that of documents.
- **Five steps on a saved batch** (`ImportBatches`, `ImportRows`): the file itself is not kept, only its headers and rows as text; a batch is seen only by the user who uploaded it (404 for others); mapping again sends the rows back to be validated; a committed batch changes no more.
- **The organization by code or name:** company, department, grade, and cost center by code; branch and position by name (the position within its department); employment and contract types by name; the line manager by employee code, of an employee or of an earlier row (rows are made in file order).
- **Similar values are reported, not taken:** an employment or contract type that differs from a known one only in case, spaces, or punctuation is `NeedsReview` with the value meant; HR corrects the file and uploads it again.
- **One create path:** the commit creates every row through the create-employee service (P3-A2), so the job rules, the required fields of `Hiring.RequiredFields`, the headcount setting, the account rules, and the first contract are the form's; each row is its own transaction with a stored `RequestId`, so a commit run again returns the employees already made.
- **Accounts:** a new account gets the `Employee` role and a random password nobody sees; the employee sets their own with "forgot password". An email of an active account without a file links the employee to it with its names (a warning); a user name left empty is the part of the email before `@`, numbered when used.
- **Missing code:** the next code of the pattern (a warning). A code given is kept and must be unused.
- **Out of the file:** identity documents, bank accounts, and pay are not imported (sensitive fields with their own permissions; pay comes in P10).
- **Audit:** batches and the created employees are audited; the staging rows are not (`ImportRow` joins the records the system writes for its own work).
- **Package fix:** `Microsoft.Bcl.Cryptography` (pulled by `Microsoft.IdentityModel.Tokens`) is pinned to 10.0.16, which clears a new high-severity advisory on 10.0.2.

**Notes for the next parts:**
- Old batches are kept; a clean-up (for example with the retention job) can come with the retention settings.
- P15-A2 (Done users as draft employees) can reuse `IImportRowReader` and `IImportRowChecks` for its checks.
