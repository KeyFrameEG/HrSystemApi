# P3-A7: Documents and expiry alerts

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P3-A4 |
| Branch | `feature/hr-p3` |
| Screens | ش09 |
| Sources | SRS FR-EMP-09; UI/UX section 9 |

Read `00-General-Plan.md` first.

## Goal

Employee documents are tracked with their expiry, and HR is alerted before they expire.

## Scope

1. **EmployeeDocument:** type (lookup), number (encrypted when identity), issue and expiry dates, file, notes, status (valid, expiring soon, expired, missing data).
2. **Replacing** a document keeps the previous one in history.
3. **Daily job:** documents reaching the alert days (setting) notify the HR holders of `HrDocument.Manage`; the notification text does not include the document file name.
4. **Endpoints:** `POST Documents/GetDocuments` (counters by status, filters), `POST Documents/AddDocument`, `POST Documents/ReplaceDocument`, `POST Documents/GetExpiring`. File rule: the employee, `HrDocument.List` within scope.

## Checks

- [ ] Statuses are computed correctly from the dates and the alert days.
- [ ] The expiry notification is sent once per document and period.
- [ ] A manager cannot open an employee's documents.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
