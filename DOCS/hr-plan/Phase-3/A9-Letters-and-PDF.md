# P3-A9: Letters, templates, and PDF

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P3-A8 |
| Branch | `feature/hr-p3` |
| Screens | ش08 |
| Sources | SRS FR-CON-03, 04; UI/UX section 9 |

Read `00-General-Plan.md` first.

## Goal

HR issues letters from templates in Arabic or English, previews them, and saves the PDF in the employee's documents.

## Scope

1. **Decide the PDF library** (section 11, point 3) and add it; the same service is used later for payslips.
2. **Templates:** type (offer, salary certificate, experience certificate, warning, contract), language, body with placeholders (employee name, code, position, hire date, end date, salary for salary certificates), company header and footer and logo.
3. **Preview** returns the filled text and the list of missing data before issuing.
4. **Issue** creates the PDF with a reference number, saves it as an employee document, and records who issued it.
5. A salary certificate needs `HrPackage.View` even when it comes from an employee request.
6. **Endpoints:** `GET Letters/GetTemplates`, `POST Letters/SaveTemplate` (`HrSettings.Manage`), `POST Letters/Preview`, `POST Letters/Issue` (`HrLetter.Issue`).

## Checks

- [ ] Arabic text renders right to left in the PDF with the company header and logo.
- [ ] Missing data is listed in the preview and blocks issuing.
- [ ] A salary certificate is refused for a user without `HrPackage.View`.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
