# P3-A7: Documents and expiry alerts

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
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

- [x] Statuses are computed correctly from the dates and the alert days (30): a national id expiring in 10 days and a passport in 5 are `ExpiringSoon`, a permit expired 40 days ago `Expired`, a permit expiring in 200 days and a medical certificate without expiry `Valid`, a medical certificate with neither number nor file and a passport without expiry `MissingData`. The counters (2, 2, 1, 2) and the status filter agree with the rows; the identity section of the file shows the same statuses.
- [x] The expiry notification is sent once per document and period: the daily job `Documents.ExpiryAlerts` triggered through Hangfire announces the two expiring documents to `admin`, `hana`, `hrm` (they see everyone) and `karim` (the head of the department, with a role holding `HrDocument.Manage`), not to `omar` (the same role, another company); a second run sends nothing; the renewed document (a new period) is announced again. The expired, far, and missing documents are not announced; the text names the employee's code and the date only.
- [x] A manager cannot open an employee's documents: the line manager without `HrDocument.List` gets 404 for the employee's documents, an empty list for their own, 403 on `GetExpiring` and `AddDocument`, and no link to the file; the employee sees and opens only their own.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the `NU1903` AutoMapper and the `NU1902` Identity warnings only); migration `P3A7_Documents` (`EmployeeDocuments.Notes`, `FileId`, `ReplacedById`, `ExpiryAlertedFor`).
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: `Documents/GetDocuments`, `GetExpiring`, `AddDocument`, `ReplaceDocument`, the daily job, and the first notification type `DocumentExpiring`; 6 new keys in both files; no new permission (`HrDocument.List` and `HrDocument.Manage` exist).

**Tests:** runtime checks on the API: p3a7 54/54; regression p3a6 67/67, p3a5 77/77, p3a4 94/94, p3a3 69/69, p3a2 77/77, p3a1 56/56, p2a4 91/91, p2a3 87/87, p2a2 97/97, p2a1 87/87, smoke 12/12; xUnit 40/40.

**Decisions:**
- **Status** is computed on reading, never stored: `MissingData` is an identity document without its number or expiry, or any other document without a number and a file; then `Expired`, `ExpiringSoon` (within `Alerts.DocumentExpiryDays`, the day itself included), `Valid`. The rule is written once, in the database query, and the file's identity section uses the same query.
- **Renewal keeps history:** `ReplaceDocument` adds a new document and points the old one to it (`ReplacedById`); a document is current while nothing replaced it. An identity type has one current document per employee (adding a second is 409 with the current one); other types (certificates) may have several. A new identity document saved through the file's identity section (P3-A4) replaces the current one the same way.
- **Who sees:** `HrDocument.List` within the scope, otherwise one's own documents only; the file of a document opens for its employee and the same holders. Adding and renewing need `HrDocument.Manage`, and one's own file is changed through a request (409), as in P3-A4.
- **Numbers** are shown in part to everyone; an identity number only to whom the identity field group allows (each view logged), so an HR specialist can record a passport without reading it back. The partial mask is shared with the file (`NumberMask`).
- **Alerts:** one daily job at 00:15 UTC; a document is announced once per expiry date (`ExpiryAlertedFor`), so a corrected date or a renewal starts a new period and a missed day is caught up. Only current documents of employees in service that have not expired yet; a document saved already expired is history and is not announced. Recipients: the active holders of `HrDocument.Manage` who see the employee (`HrEmployee.ViewAll`, or the relationship scope). The text names the employee code and the date, never the file.

**Notes for the next parts:**
- P3-A8 (contracts) can follow the same pattern for its expiry job (`Alerts.ContractExpiryDays`) and register its notification type in `NotificationTypes`.
- The employee is not notified of their own expiring document; it can be added with the self-service requests (P4) if wanted.
