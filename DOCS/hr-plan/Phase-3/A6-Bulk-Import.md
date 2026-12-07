# P3-A6: Bulk import and data quality

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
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
4. File format and batch size are settings (pending decision).

## Checks

- [ ] A file with valid and invalid rows imports the valid ones and reports each invalid one.
- [ ] Importing the same file twice creates no duplicates.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
