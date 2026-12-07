# P1-A7: Private files and signed URLs

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
| Depends on | P1-A3 |
| Branch | `feature/hr-p1` |
| Screens | Every screen with attachments |
| Sources | SRS SEC-05, UI/UX section 27 (files) |

Read `00-General-Plan.md` first.

## Goal

Every HR file is stored privately and opens only through a short-lived signed URL for a user allowed to see it.

## Scope

1. **Upload rules** copied from Done's `UploadRules` and `UploadPaths`: kinds (document, image), allowed extensions and content checks, size limits per kind (from settings), path traversal protection.
2. **Storage** outside the web root, in folders per area (`Employees/{id}/Documents`, `Contracts`, `Letters`, `Requests`, `Payslips`, `Candidates`). A `StoredFile` row per file (owner area, owner id, original name, size, uploader).
3. **Signed URLs:** `POST Files/SignUrls` (list of file names) returns a URL per file the user may open; `GET Files/Open` validates the signature and expiry. Copied from Done's `PrivateFiles` and `FileAccessRules`.
4. **File rules** registry: each area registers a rule (`CanOpen(user, file)`) in its part; until then only System Admin opens files.
5. Replacing a file keeps the old one when history matters (documents, contracts), and deletes it only when the part says so.

## Checks

- [x] A dangerous or oversized file is rejected with its message: 400 with the reason under the file's form field, in both languages, and nothing written to disk. Refused: an empty file ("The file is empty."); a dangerous extension anywhere in the name (`tool.exe`, `invoice.exe.pdf`, `invoice.pdf.exe`, `drawing.svg`, `page.html`, `run.Bat`: "This file type is not allowed for security reasons."); an extension not of its kind (`notes.txt`, no extension, `.webp` as a document, `.pdf` as an image: "This file extension is not allowed here."); over the limit (10 MB document, 5 MB image: "The file is larger than the allowed size (10 MB)."; exactly 10 MB is accepted); content that does not match the extension (a PNG named `.pdf`, text named `.docx`, a 2-byte PNG, a 4-byte WebP: "The file content does not match its extension."); a name over 255 characters. A request over the server limit (largest file + 1 MB) answers 400 `errors.body` "The request is larger than allowed. The largest file allowed is 10 MB."; with `Files:MaxDocumentMb` = 40 a 35 MB document is stored and a 45 MB request gets the same message with 40 MB. Accepted: PDF, PNG (`photo.PNG`), WebP, DOCX, DOC, JPG, each with the type checked at upload; `../../../evil.pdf` and `..\..\evil2.pdf` are stored inside the area folder under a new random name with their names cut to `evil.pdf` and `evil2.pdf`.
- [x] A file opens with a valid signed URL, and not after expiry or with a changed signature: `Open` serves the same bytes with no token, with the stored type, `nosniff`, `no-store`, inline under the original (Arabic) name, and answers a range request with 206. A changed signature, another file's name, another or unknown user, a later expiry, or a missing part answers 401 "The file link is not valid." / "رابط الملف غير صالح."; a past expiry 401 "The file link has expired. Open the file from the page again."; with `SignedUrlMinutes` = 1 a real link opens, then answers 401 expired after its minute. A link also stops when the user's permissions change (stamp) or the user is deactivated. A deleted file row, a file missing on disk, and a row whose folder points outside the root answer 404.
- [x] A user without the rule gets no URL for the file: a user with no role, and the HR Manager, get `url: null` for an employee document (no rule for that area yet); a test rule for one area (removed after the check) gave a URL only for the file it allowed, and the URL opened; the System Admin gets a URL for every file. An unknown name also gets `url: null`, the same answer on purpose. `SignUrls` without a token: 401; no names, `null`, or more than 200 names: 400 `errors.names`; an empty or too long name: 400 `names[i]`.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the 12 `NU1903` AutoMapper warnings only); migration `P1A7_PrivateFiles` added (`StoredFiles`), `has-pending-model-changes`: no changes.
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: `Files/SignUrls` and `Files/Open` are documented with the upload refusals; 10 new keys in both files (88 each); no new permission.

Runtime checks: 91 of 91 on a throwaway database over two starts (removed after, with its stored files), through a temporary upload endpoint and a temporary rule that were deleted before the commit. The 102 checks of P1-A6, 82 of P1-A5 and 58 of P1-A4 still pass. `DoneHR_Dev` was upgraded by the start (`P1A7_PrivateFiles` applied; `SignUrls` and `Open` answer). A start with `SignedUrlMinutes` = 0 stops with "'Files:SignedUrlMinutes' must be between 1 and 1440.". The logs have no error, token, password, or link signature.

**How it works:**
- `IFileStore.AddAsync(new FileUpload(file, UploadKind.Document, FileArea.EmployeeDocuments, employeeId))` checks the file (`UploadRules`), writes it as `{root}/{area folder}/{random}.ext`, and adds its `StoredFile` row (area, owner id, stored name, folder, original name, type, size; `CreatedBy` is the uploader) without saving: the caller saves it with its own record, so both are stored together. A file is never overwritten; replacing one stores a new file, and the old one stays until the owning part removes it on purpose.
- The storage root and limits are configuration (section `Files`): `RootPath` (default `App_Data/Files` under the API folder, ignored by git; outside any web root), `SignedUrlMinutes` (30, at most 1440), `MaxDocumentMb` (10), `MaxImageMb` (5). They are installation settings, not HR screen settings. The server's request limit follows them (largest file + 1 MB), so a larger configured size works.
- `POST Files/SignUrls` signs a URL to `GET Files/Open` for each file the user may open. The signature is an HMAC of the name, the user, the expiry, and the user's security stamp, with a key derived from the JWT signing key; nothing is stored per link.
- Who may open: a System Admin opens every file; anyone else only through the `IFileAccessRule` of the file's area. Until a part registers its rule, its files open for System Admins only.

**Notes for the next parts:**
- An upload endpoint takes `multipart/form-data` with an `IFormFile` in its VM (the BLL references ASP.NET Core for that), calls `IFileStore.AddAsync`, keeps the returned `StoredFile` (or its `StoredName`) on its record, and saves once. Return `StoredName` to the frontend; never a path.
- Each area's part adds one `IFileAccessRule` in the BLL (registered by convention) with the same scope as the screen that lists the file: P3-A7 employee documents, P3-A8 contracts, P3-A9 letters, P4-A2 request attachments, P11-A4 payslips, P13-A2 candidates (`FileArea`). Only one rule per area: a second one stops the start.
- A part that deletes a replaced file (only when history does not matter) marks the `StoredFile` deleted and removes the file on disk after its save.
- If a file is written but the caller's save then fails, the file stays on disk with no row: it can never be opened. A cleanup of such files can be added with the jobs of P1-A10 if they ever matter.
