# P3-A9: Letters, templates, and PDF

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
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

- [x] The preview HTML has the header, footer, and logo of the employee's company, right to left for an Arabic letter and left to right for an English one: the Arabic preview is `dir="rtl" lang="ar"` with the logo as a `data:image/png` URI, the company's Arabic name, header, and footer, and the employee's Arabic name and position; the English one is `dir="ltr"` with the English header, footer, and names.
- [x] Issuing without a file, or with a file that is not a PDF, is refused; a retry does not create a second letter: no file is 400 "This field is required.", a PNG and a PNG renamed `.pdf` are 400 on `file`, and nothing is saved; a retry with the same issue key returns the same letter with no new letter or file.
- [x] Missing data is listed in the preview and blocks issuing: an experience certificate of an employee in service lists `endDate` ("Service end date", marked in the letter) and its issue is 409 with the list; an empty recipient and a salary certificate without pay terms are listed too; for an employee who resigned the end date is filled and nothing is missing.
- [x] A salary certificate is refused for a user without `HrPackage.View`: the HR manager gets 403 on its preview, and on any template using `{{salary}}`; the holder of `HrPackage.View` sees the pay terms of the standing contract (the view logged) and issues it; its PDF opens for them and for the employee, not for the HR specialist or a line manager.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the `NU1903` AutoMapper and the `NU1902` Identity warnings only); migration `P3A9_Letters` (`LetterTemplates`, `IssuedLetters`).
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: `Letters/GetTemplates`, `SaveTemplate`, `Preview`, `Issue`; 18 new keys in both files (the messages and the 12 placeholder labels); the system document type `DocumentType.Letter` ("خطاب" / "Letter"); no new permission (`HrLetter.Issue`, `HrSettings.Manage`, `HrPackage.View` exist).

**Tests:** runtime checks on the API: p3a9 57/57; regression p3a8 77/77, p3a7 54/54, p3a6 67/67, p3a5 77/77, p3a4 94/94, p3a3 69/69, p3a2 77/77, p3a1 56/56, p2a4 91/91, p2a3 87/87, p2a2 97/97, p2a1 87/87, smoke 12/12; xUnit 40/40.

**Decisions:**
- **The reference is shown at the preview:** the PDF is made in the browser from the preview, so the preview shows the reference the issue will take (`<company code>/<year>/<number>`, counted per company and year, no new setting) and the issue refuses another one (409, preview again). Nothing is written by a preview, so no number is lost. Two issues at the same moment meet the unique index and the second gets the same 409.
- **The issue date is today** (the server's day); a letter is not backdated.
- **Templates:** one per type and language, seeded for the five types in Arabic and English and edited by `HrSettings.Manage` (`SaveTemplate` replaces it; the change is audited). The issued letter keeps the HTML it was made from, so a later template change does not touch it. `GetTemplates` is open to the issuers and the template editors.
- **Template HTML is an allow-list** (text formatting tags, quoted `class`/`style`/`dir`/`align`/`colspan`/`rowspan`, no loading or script in values): the HTML is written by HR and shown in another user's browser, so script, links, images, frames, and comments are refused at save, and every value is HTML-encoded when filled. No package was added.
- **The logo is a data URI** inside the HTML, so the browser draws it into the PDF without a cross-origin fetch.
- **Salary:** a salary certificate, or any template using `{{salary}}`, needs `HrPackage.View`; the salary is the pay terms of the standing contract (P3-A8) until the salary packages (P10-A2); the view is logged. The letter's HTML is encrypted at rest, and its PDF (`EmployeeLetters` area) opens for the employee and for a holder of `HrDocument.List` or `HrLetter.Issue` in scope, with `HrPackage.View` or `HrPayroll.View` when it carries the pay.
- **The PDF is an employee document** of the new system type `DocumentType.Letter`, its notes the reference, so the documents screen lists it; only a PDF is accepted (`UploadKind.Pdf`, signature checked).
- **Who:** employees in scope, in service or not (an experience certificate follows the service), never oneself (409; the employee asks through a request in P4). The end of service is the latest resignation or termination; missing while in service.
- **Idempotency:** the screen makes one `issueKey` per letter; a retry of the same issuer returns the letter already issued.

**Notes for the next parts:**
- P4 (requests): a letter request ends in `Letters/Issue` by HR; a salary certificate still needs `HrPackage.View`.
- P10-A2: `{{salary}}` can read the salary package of the day instead of the contract's pay terms.
- P11-A4 (payslips) can reuse `LetterHtml.Wrap` for the company's header, footer, and logo.
