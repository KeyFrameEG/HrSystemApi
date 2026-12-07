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

HR issues letters from templates in Arabic or English, previews them, and the issued letter is saved as a PDF in the employee's documents.

## Scope

1. **PDF in the browser, like the Reqaba project** (decision 2026-12-06): the backend builds the filled HTML (template, data, the header, footer, and logo of the employee's company, right to left for Arabic); the frontend turns it into a PDF in the browser. No PDF library and no browser on the server. Payslips use the same way (P11-A4).
2. **Templates:** type (offer, salary certificate, experience certificate, warning, contract), language, HTML body with placeholders (employee name, code, position, hire date, end date, salary for salary certificates), company header and footer and logo.
3. **Preview** returns the filled HTML and the list of missing data before issuing.
4. **Issue** checks the data again, gives a reference number, and receives the PDF the frontend made from the preview (upload rules of P1-A7: PDF only, size limit). It saves the file as an employee document and records who issued it. A retry with the same issue key never creates a second letter.
5. A salary certificate needs `HrPackage.View` even when it comes from an employee request.
6. **Endpoints:** `GET Letters/GetTemplates`, `POST Letters/SaveTemplate` (`HrSettings.Manage`), `POST Letters/Preview`, `POST Letters/Issue` (`HrLetter.Issue`).

## Checks

- [ ] The preview HTML has the header, footer, and logo of the employee's company, right to left for an Arabic letter and left to right for an English one.
- [ ] Issuing without a file, or with a file that is not a PDF, is refused; a retry does not create a second letter.
- [ ] Missing data is listed in the preview and blocks issuing.
- [ ] A salary certificate is refused for a user without `HrPackage.View`.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
